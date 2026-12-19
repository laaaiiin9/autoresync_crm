using AutoResync.api.DTOs.Tenant.Employees;
using AutoResync.api.Helpers;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Authentication;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.Notifications;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class EmployeeService : IEmployeeService
{
    private readonly TenantDbContext _db;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _tenantContext;
    private readonly IAccountDirectoryService _accountDirectoryService;
    private readonly IPasswordHasher _passwordHasher;

    public EmployeeService(
        TenantDbContext db,
        PlatformDbContext platformDb,
        ITenantContext tenantContext,
        IAccountDirectoryService accountDirectoryService,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _platformDb = platformDb;
        _tenantContext = tenantContext;
        _accountDirectoryService = accountDirectoryService;
        _passwordHasher = passwordHasher;
    }

    private async Task<bool> IsCallerOwnerAsync(CancellationToken ct)
    {
        if (!_tenantContext.UserId.HasValue) return false;
        return await _db.UserRoles.AsNoTracking()
            .AnyAsync(ur => ur.UserId == _tenantContext.UserId.Value && ur.Role.Name == SystemRoles.Owner, ct);
    }

    private static bool IsAssignableEmployeeRole(string? roleName) =>
        string.Equals(roleName, SystemRoles.Manager, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(roleName, SystemRoles.Receptionist, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(roleName, SystemRoles.Mechanic, StringComparison.OrdinalIgnoreCase);

    private static bool IsOwnerEmployee(Employee entity)
    {
        if (string.Equals(entity.Position, SystemRoles.Owner, StringComparison.OrdinalIgnoreCase))
            return true;
        if (entity.User?.UserRoles != null &&
            entity.User.UserRoles.Any(ur => string.Equals(ur.Role?.Name, SystemRoles.Owner, StringComparison.OrdinalIgnoreCase)))
            return true;
        return false;
    }

    public async Task<PagedResult<EmployeeDto>> GetAllAsync(EmployeeQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var q = query.IncludeArchived ? _db.Employees.IgnoreQueryFilters() : _db.Employees.AsQueryable();
        q = q.Include(e => e.Branch).Include(e => e.User).ThenInclude(u => u!.UserRoles).ThenInclude(ur => ur.Role).AsNoTracking();

        if (_tenantContext.AuthorizedBranchIds.Count > 0)
        {
            q = q.Where(e => _tenantContext.AuthorizedBranchIds.Contains(e.BranchId));
        }

        if (query.BranchId.HasValue) q = q.Where(e => e.BranchId == query.BranchId.Value);
        if (!string.IsNullOrWhiteSpace(query.Position)) q = q.Where(e => e.Position == query.Position);
        if (!string.IsNullOrWhiteSpace(query.RoleName))
            q = q.Where(e => e.User != null && e.User.UserRoles.Any(ur => ur.Role.Name == query.RoleName));

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Skip((page - 1) * size).Take(size)
            .Select(e => Map(e)).ToListAsync(ct);

        return new PagedResult<EmployeeDto> { Items = items, TotalCount = total, PageNumber = page, PageSize = size };
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Employees.IgnoreQueryFilters()
            .Include(e => e.Branch).Include(e => e.User).ThenInclude(u => u!.UserRoles).ThenInclude(ur => ur.Role)
            .AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);
        return Map(entity);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequestDto request, CancellationToken ct = default)
    {
        var roleName = !string.IsNullOrWhiteSpace(request.RoleName)
            ? request.RoleName.Trim()
            : (!string.IsNullOrWhiteSpace(request.Position) ? request.Position.Trim() : SystemRoles.Mechanic);

        var isCallerOwner = await IsCallerOwnerAsync(ct);
        if (!IsAssignableEmployeeRole(roleName))
        {
            throw new DomainException("Employees can only be assigned the Manager, Receptionist, or Mechanic role.");
        }

        // Enforce Subscription Plan MaxUsers limit (Starter: 5, Professional: 15, Enterprise: Unlimited)
        if (_tenantContext.TenantId.HasValue)
        {
            var latestSub = await _platformDb.Subscriptions
                .Include(s => s.SubscriptionPlan)
                .AsNoTracking()
                .Where(s => s.TenantId == _tenantContext.TenantId.Value && !s.IsDeleted)
                .OrderByDescending(s => s.EndDate)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync(ct);

            var maxUsers = latestSub?.SubscriptionPlan?.MaxUsers > 0 ? latestSub.SubscriptionPlan.MaxUsers : 5;
            var planName = latestSub?.SubscriptionPlan?.Name ?? "Starter";
            var currentActiveUsers = await _db.Users.AsNoTracking().CountAsync(u => !u.IsDeleted && u.Status == AccountStatus.Active, ct);

            if (currentActiveUsers >= maxUsers)
            {
                throw new DomainException(
                    $"User account limit reached ({currentActiveUsers}/{maxUsers}) for your {planName} plan. Please upgrade your subscription plan to add more user accounts.");
            }
        }

        // Only the Owner can freely assign branches; non-Owners are locked to their own authorized branch
        int branchId = request.BranchId;
        if (!isCallerOwner)
        {
            if (_tenantContext.AuthorizedBranchIds.Count == 0 || !_tenantContext.AuthorizedBranchIds.Contains(branchId))
            {
                if (_tenantContext.AuthorizedBranchIds.Count > 0)
                {
                    branchId = _tenantContext.AuthorizedBranchIds[0];
                }
                else
                {
                    throw new ForbiddenException("Only the Owner can assign employees to other branches.");
                }
            }
        }

        var code = string.IsNullOrWhiteSpace(request.EmployeeCode)
            ? $"EMP-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(100, 999)}"
            : request.EmployeeCode.Trim().ToUpperInvariant();

        if (await _db.Employees.IgnoreQueryFilters().AnyAsync(e => e.EmployeeCode == code, ct))
        {
            code = $"EMP-{Random.Shared.Next(10000, 99999)}";
        }

        var normalizedPhone = PhoneNormalizer.NormalizeE164(request.ContactNumber);

        int? createdUserId = null;
        if (request.CreateUserAccount)
        {
            if (string.IsNullOrWhiteSpace(request.InitialPassword) || request.InitialPassword.Length < 8)
            {
                throw new DomainException("Initial password must be at least 8 characters when creating a login account.");
            }

            if (!_tenantContext.TenantId.HasValue)
            {
                throw new ForbiddenException("Tenant context is required to create a user account.");
            }

            await _accountDirectoryService.EnsureEmailAvailableAsync(request.Email, ct);

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct)
                ?? throw new NotFoundException("Role", roleName);

            var user = new User
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = request.Email.Trim(),
                NormalizedEmail = _accountDirectoryService.NormalizeEmail(request.Email),
                PasswordHash = _passwordHasher.HashPassword(request.InitialPassword),
                Status = AccountStatus.Active,
                CreatedBy = _tenantContext.UserId
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            _db.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = branchId, IsPrimary = true });
            await _db.SaveChangesAsync(ct);

            await _accountDirectoryService.RegisterTenantAccountAsync(request.Email, _tenantContext.TenantId.Value, user.Id, ct);
            createdUserId = user.Id;
        }

        var employee = new Employee
        {
            UserId = createdUserId,
            BranchId = branchId,
            EmployeeCode = code,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            ContactNumber = normalizedPhone,
            Position = roleName,
            Specialization = null,
            HireDate = request.HireDate,
            IsActive = true,
            CreatedBy = _tenantContext.UserId
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        _db.TenantAuditLogs.Add(new TenantAuditLog
        {
            BranchId = employee.BranchId,
            ActorUserId = _tenantContext.UserId,
            ActorEmail = _tenantContext.Email,
            Action = "Employee.Created",
            EntityName = nameof(Employee),
            EntityId = employee.Id.ToString(),
            Details = $"Created employee '{employee.FirstName} {employee.LastName}' ({roleName})."
        });
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(employee.Id, ct);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequestDto request, CancellationToken ct = default)
    {
        var entity = await _db.Employees
            .Include(e => e.User)
            .ThenInclude(u => u!.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        if (entity.UserId.HasValue && _tenantContext.UserId.HasValue && entity.UserId.Value == _tenantContext.UserId.Value)
        {
            throw new ForbiddenException("You cannot edit your own account.");
        }

        var isCallerOwner = await IsCallerOwnerAsync(ct);
        if (!isCallerOwner && IsOwnerEmployee(entity))
        {
            throw new ForbiddenException("Only the Owner can modify Owner accounts.");
        }

        var roleName = !string.IsNullOrWhiteSpace(request.RoleName)
            ? request.RoleName.Trim()
            : (!string.IsNullOrWhiteSpace(request.Position) ? request.Position.Trim() : entity.Position);

        // Existing Owner accounts may keep their Owner role; nobody can be promoted to Owner from Employees
        bool keepsExistingOwnerRole = IsOwnerEmployee(entity) && string.Equals(roleName, SystemRoles.Owner, StringComparison.OrdinalIgnoreCase);
        if (!keepsExistingOwnerRole && !IsAssignableEmployeeRole(roleName))
        {
            throw new DomainException("Employees can only be assigned the Manager, Receptionist, or Mechanic role.");
        }

        // Only Owner can reassign branches
        if (isCallerOwner)
        {
            entity.BranchId = request.BranchId;
        }
        else if (request.BranchId != entity.BranchId)
        {
            throw new ForbiddenException("Only the Owner can reassign an employee's branch.");
        }

        entity.FirstName = request.FirstName.Trim();
        entity.LastName = request.LastName.Trim();
        entity.ContactNumber = PhoneNormalizer.NormalizeE164(request.ContactNumber);
        entity.Position = roleName;
        entity.IsActive = request.IsActive;
        entity.UpdatedBy = _tenantContext.UserId;

        if (entity.UserId.HasValue)
        {
            var userId = entity.UserId.Value;

            if (entity.User != null)
            {
                entity.User.FirstName = entity.FirstName;
                entity.User.LastName = entity.LastName;
            }

            if (!string.IsNullOrWhiteSpace(roleName))
            {
                var targetRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct)
                    ?? throw new NotFoundException("Role", roleName);

                var currentRoles = await _db.UserRoles.Where(ur => ur.UserId == userId).ToListAsync(ct);
                if (!currentRoles.Any(ur => ur.RoleId == targetRole.Id) || currentRoles.Count > 1)
                {
                    _db.UserRoles.RemoveRange(currentRoles);
                    _db.UserRoles.Add(new UserRole { UserId = userId, RoleId = targetRole.Id });

                    _db.TenantAuditLogs.Add(new TenantAuditLog
                    {
                        BranchId = entity.BranchId,
                        ActorUserId = _tenantContext.UserId,
                        ActorEmail = _tenantContext.Email,
                        Action = "Employee.RoleChanged",
                        EntityName = nameof(Employee),
                        EntityId = entity.Id.ToString(),
                        Details = $"Updated role for '{entity.FirstName} {entity.LastName}' to '{targetRole.Name}'."
                    });
                }
            }

            // Ensure primary UserBranch stays aligned with the employee's branch
            var hasBranch = await _db.UserBranches.AnyAsync(ub => ub.UserId == userId && ub.BranchId == entity.BranchId, ct);
            if (!hasBranch)
            {
                var existingBranches = await _db.UserBranches.Where(ub => ub.UserId == userId).ToListAsync(ct);
                _db.UserBranches.RemoveRange(existingBranches);
                _db.UserBranches.Add(new UserBranch { UserId = userId, BranchId = entity.BranchId, IsPrimary = true });
            }
        }

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Employees
            .Include(e => e.User)
            .ThenInclude(u => u!.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        if (entity.UserId.HasValue && _tenantContext.UserId.HasValue && entity.UserId.Value == _tenantContext.UserId.Value)
        {
            throw new ForbiddenException("You cannot deactivate your own account.");
        }

        if (!await IsCallerOwnerAsync(ct) && IsOwnerEmployee(entity))
        {
            throw new ForbiddenException("Only the Owner can deactivate Owner accounts.");
        }

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Employees.IgnoreQueryFilters()
            .Include(e => e.User)
            .ThenInclude(u => u!.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        if (!await IsCallerOwnerAsync(ct) && IsOwnerEmployee(entity))
        {
            throw new ForbiddenException("Only the Owner can restore Owner accounts.");
        }

        entity.IsDeleted = false;
        entity.IsActive = true;
        entity.DeletedAt = null;
        entity.DeletedBy = null;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<EmployeeAccountInfoDto> GetAccountInfoAsync(int id, CancellationToken ct = default)
    {
        if (!await IsCallerOwnerAsync(ct))
        {
            throw new ForbiddenException("Only the Owner can recover employee accounts.");
        }

        var entity = await _db.Employees
            .Include(e => e.User)
            .ThenInclude(u => u!.UserRoles)
            .ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        if (entity.UserId.HasValue && _tenantContext.UserId.HasValue && entity.UserId.Value == _tenantContext.UserId.Value)
        {
            throw new ForbiddenException("You cannot recover your own account. Contact the Super Admin if needed.");
        }

        return new EmployeeAccountInfoDto
        {
            EmployeeId = entity.Id,
            EmployeeFullName = $"{entity.FirstName} {entity.LastName}".Trim(),
            RoleName = entity.User?.UserRoles.Select(ur => ur.Role.Name).FirstOrDefault() ?? entity.Position,
            HasLoginAccount = entity.User != null,
            CurrentEmail = entity.User?.Email ?? entity.Email,
            IsLockedOut = entity.User?.LockoutEndsAt != null && entity.User.LockoutEndsAt > DateTime.UtcNow
        };
    }

    public async Task<EmployeeAccountInfoDto> RecoverAccountAsync(int id, RecoverEmployeeAccountRequestDto request, CancellationToken ct = default)
    {
        if (!await IsCallerOwnerAsync(ct))
        {
            throw new ForbiddenException("Only the Owner can recover employee accounts.");
        }

        if (string.IsNullOrWhiteSpace(request.NewEmail) && string.IsNullOrWhiteSpace(request.NewPassword))
        {
            throw new DomainException("Provide a new login email, a new password, or both.");
        }

        var entity = await _db.Employees
            .Include(e => e.User)
            .ThenInclude(u => u!.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        if (entity.UserId.HasValue && _tenantContext.UserId.HasValue && entity.UserId.Value == _tenantContext.UserId.Value)
        {
            throw new ForbiddenException("You cannot recover your own account.");
        }

        if (entity.User == null)
        {
            throw new DomainException("This employee does not have a login account yet.");
        }

        var changes = new List<string>();
        var user = entity.User;

        if (!string.IsNullOrWhiteSpace(request.NewEmail))
        {
            var newEmail = request.NewEmail.Trim();
            var newNorm = _accountDirectoryService.NormalizeEmail(newEmail);
            var oldEmail = user.Email;
            var oldNorm = user.NormalizedEmail;

            if (!string.Equals(newNorm, oldNorm, StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _platformDb.AccountDirectory
                    .AsNoTracking()
                    .AnyAsync(a => a.NormalizedEmail == newNorm && !(a.TenantId == _tenantContext.TenantId && a.TenantUserId == user.Id), ct);

                if (exists)
                {
                    throw new ConflictException($"The email '{newEmail}' is already in use by another account.");
                }

                var dirEntry = await _platformDb.AccountDirectory
                    .FirstOrDefaultAsync(a => a.TenantId == _tenantContext.TenantId && a.TenantUserId == user.Id, ct);

                if (dirEntry != null)
                {
                    dirEntry.NormalizedEmail = newNorm;
                    await _platformDb.SaveChangesAsync(ct);
                }

                user.Email = newEmail;
                user.NormalizedEmail = newNorm;
                entity.Email = newEmail;
                changes.Add($"Email updated ({oldEmail} -> {newEmail})");
            }
        }

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Length < 8)
            {
                throw new DomainException("New password must be at least 8 characters.");
            }

            user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
            user.FailedLoginAttempts = 0;
            user.LockoutEndsAt = null;
            changes.Add("Password reset and lockout cleared");
        }

        if (changes.Count > 0)
        {
            _db.TenantAuditLogs.Add(new TenantAuditLog
            {
                BranchId = entity.BranchId,
                ActorUserId = _tenantContext.UserId,
                ActorEmail = _tenantContext.Email,
                Action = "Employee.AccountRecovered",
                EntityName = nameof(Employee),
                EntityId = entity.Id.ToString(),
                Details = $"Owner recovered account for '{entity.FirstName} {entity.LastName}': {string.Join("; ", changes)}."
            });
            await _db.SaveChangesAsync(ct);
        }

        return await GetAccountInfoAsync(id, ct);
    }

    private static EmployeeDto Map(Employee e) => new()
    {
        Id = e.Id,
        UserId = e.UserId,
        BranchId = e.BranchId,
        BranchName = e.Branch?.Name ?? string.Empty,
        EmployeeCode = e.EmployeeCode,
        FirstName = e.FirstName,
        LastName = e.LastName,
        Email = e.Email,
        ContactNumber = e.ContactNumber,
        Position = e.Position,
        Specialization = e.Specialization,
        HireDate = e.HireDate,
        IsActive = e.IsActive,
        IsDeleted = e.IsDeleted,
        RoleName = e.User?.UserRoles.Select(ur => ur.Role.Name).FirstOrDefault()
    };
}
