using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Customers;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.Loyalty;
using AutoResync.domain.Entities.Tenant.Payments;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Entities.Tenant.Vehicles;
using AutoResync.domain.Enums;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.infrastructure.Persistence.Tenant.Seeders;

/// <summary>
/// Idempotently seeds 200 realistic main automotive repair transactions (Repair Jobs, Services,
/// Mechanic Assignments, Status History, Payments, Receipts, Customer Feedback/Complaints,
/// Inquiries with Follow-ups, and Loyalty Points) across multiple branches and the past 6 months.
/// </summary>
public static class TenantDemoDataSeeder
{
    public static async Task<int> SeedMainTransactionsAsync(
        TenantDbContext db,
        int transactionCount = 250,
        CancellationToken ct = default,
        int maxBranches = 3)
    {
        // Idempotency guard: if seeded repair jobs already exist, still ensure engagement data (feedbacks, complaints, inquiries) is topped up
        var alreadySeeded = await db.RepairJobs.IgnoreQueryFilters()
            .CountAsync(r => r.JobNumber.StartsWith("SEED-RJ-"), ct);
        if (alreadySeeded >= transactionCount)
        {
            return await SeedEngagementDataAsync(db, 120, 110, 120, ct);
        }

        var rng = new Random(20261201);

        // 1. Ensure Branches exist up to plan's maxBranches (capped at 3) for multi-branch BI comparison
        var targetBranches = Math.Clamp(maxBranches, 1, 3);
        var branches = await db.Branches.IgnoreQueryFilters().Where(b => !b.IsDeleted).ToListAsync(ct);
        var extraBranches = new[]
        {
            ("BR-NORTH", "Northside Service Center", "124 Commonwealth Ave, Quezon City", "0917-555-0102", "north@autoresync.local"),
            ("BR-SOUTH", "Southbound Auto Hub", "88 Alabang-Zapote Rd, Muntinlupa", "0917-555-0103", "south@autoresync.local")
        };

        foreach (var (code, name, addr, phone, email) in extraBranches)
        {
            if (branches.Count >= targetBranches) break;
            if (!await db.Branches.IgnoreQueryFilters().AnyAsync(b => b.Code == code, ct))
            {
                var b = new Branch
                {
                    Code = code,
                    Name = name,
                    Address = addr,
                    ContactNumber = phone,
                    Email = email,
                    IsActive = true
                };
                db.Branches.Add(b);
                await db.SaveChangesAsync(ct);
                branches.Add(b);
            }
        }

        if (branches.Count == 0)
        {
            var main = new Branch
            {
                Code = "BR-MAIN",
                Name = "Main Service Branch",
                Address = "100 EDSA, Makati City",
                ContactNumber = "0917-555-0101",
                Email = "main@autoresync.local",
                IsActive = true
            };
            db.Branches.Add(main);
            await db.SaveChangesAsync(ct);
            branches.Add(main);
        }

        // 2. Ensure at least 5 active Mechanics exist across branches
        var mechanics = await db.Employees.IgnoreQueryFilters()
            .Where(e => !e.IsDeleted && e.IsActive && e.Position.ToLower().Contains("mechanic"))
            .ToListAsync(ct);

        var demoMechanics = new[]
        {
            ("SEED-EMP-01", "Ramon", "Villanueva", "Engine & Transmission"),
            ("SEED-EMP-02", "Carlo", "Mendoza", "Brake & Suspension"),
            ("SEED-EMP-03", "Jerome", "Bautista", "Aircon & Electrical"),
            ("SEED-EMP-04", "Dennis", "Ramos", "Diagnostics & PMS"),
            ("SEED-EMP-05", "Alvin", "Castillo", "General Automotive")
        };

        for (int i = 0; i < demoMechanics.Length && mechanics.Count < 5; i++)
        {
            var (code, fn, ln, spec) = demoMechanics[i];
            if (!await db.Employees.IgnoreQueryFilters().AnyAsync(e => e.EmployeeCode == code, ct))
            {
                var emp = new Employee
                {
                    BranchId = branches[i % branches.Count].Id,
                    EmployeeCode = code,
                    FirstName = fn,
                    LastName = ln,
                    Email = $"{fn.ToLower()}.{ln.ToLower()}.{i + 1}@autoresync.local",
                    ContactNumber = $"0917-800-010{i + 1}",
                    Position = "Mechanic",
                    Specialization = spec,
                    IsActive = true
                };
                db.Employees.Add(emp);
                await db.SaveChangesAsync(ct);
                mechanics.Add(emp);
            }
        }

        // 3. Ensure 35 realistic Customers & Vehicles
        var firstNames = new[]
        {
            "Miguel", "Andrea", "Paolo", "Clarissa", "Rafael", "Bianca", "Joshua", "Patricia",
            "Kenneth", "Camille", "Gabriel", "Nicole", "Christian", "Angela", "Daniel", "Katrina",
            "Adrian", "Samantha", "Vincent", "Michelle", "Francis", "Denise", "Lorenzo", "Isabel",
            "Mark", "Tricia", "Nathan", "Hannah", "Jericho", "Bea", "Dominic", "Elaine", "Enrique", "Giselle", "Marco"
        };
        var lastNames = new[]
        {
            "Santos", "Reyes", "Cruz", "Garcia", "Torres", "Flores", "Rivera", "Gomez",
            "Diaz", "Morales", "Aquino", "Castro", "Del Rosario", "Fernandez", "Navarro", "Pascual",
            "Soriano", "Salazar", "Valdez", "Ocampo", "Lim", "Tan", "Chua", "Sy"
        };
        var vehicleCatalog = new[]
        {
            ("Toyota", "Vios", "Sedan"),
            ("Toyota", "Innova", "Van"),
            ("Toyota", "Fortuner", "SUV"),
            ("Honda", "Civic", "Sedan"),
            ("Honda", "CR-V", "SUV"),
            ("Mitsubishi", "Montero Sport", "SUV"),
            ("Mitsubishi", "Mirage G4", "Sedan"),
            ("Ford", "Ranger", "Pickup"),
            ("Suzuki", "Ertiga", "Van"),
            ("Nissan", "Navara", "Pickup"),
            ("Hyundai", "Accent", "Hatchback"),
            ("Isuzu", "D-Max", "Pickup")
        };
        var colors = new[] { "White", "Silver", "Black", "Gray", "Red", "Blue" };

        var customers = await db.Customers.IgnoreQueryFilters().Where(c => !c.IsDeleted).ToListAsync(ct);
        for (int i = 1; i <= 35; i++)
        {
            var code = $"SEED-CUST-{i:D3}";
            if (customers.Any(c => c.CustomerCode == code)) continue;

            var fn = firstNames[(i - 1) % firstNames.Length];
            var ln = lastNames[(i * 3) % lastNames.Length];
            var branch = branches[(i - 1) % branches.Count];

            var customer = new Customer
            {
                BranchId = branch.Id,
                CustomerCode = code,
                FirstName = fn,
                LastName = ln,
                Email = $"{fn.ToLower()}.{ln.ToLower().Replace(" ", "")}{i}@mail.local",
                ContactNumber = $"0917-{rng.Next(100, 999)}-{rng.Next(1000, 9999)}",
                Address = $"{rng.Next(10, 999)} Katipunan St, Metro Manila",
                IsActive = true
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync(ct);
            customers.Add(customer);
        }

        var vehicles = await db.Vehicles.IgnoreQueryFilters().Where(v => !v.IsDeleted).ToListAsync(ct);
        foreach (var cust in customers)
        {
            if (vehicles.Any(v => v.CustomerId == cust.Id)) continue;

            var (make, model, vtype) = vehicleCatalog[rng.Next(vehicleCatalog.Length)];
            var plate = $"N{(char)('A' + rng.Next(26))}{(char)('A' + rng.Next(26))}-{rng.Next(1000, 9999)}";
            while (await db.Vehicles.IgnoreQueryFilters().AnyAsync(v => v.PlateNumber == plate, ct))
            {
                plate = $"N{(char)('A' + rng.Next(26))}{(char)('A' + rng.Next(26))}-{rng.Next(1000, 9999)}";
            }

            var v = new Vehicle
            {
                CustomerId = cust.Id,
                PlateNumber = plate,
                Make = make,
                Model = model,
                Year = rng.Next(2016, 2026),
                VehicleType = vtype,
                Color = colors[rng.Next(colors.Length)],
                Mileage = rng.Next(12000, 115000),
                IsActive = true
            };
            db.Vehicles.Add(v);
            await db.SaveChangesAsync(ct);
            vehicles.Add(v);
        }

        // 4. Ensure active Loyalty Program
        var loyaltyProgram = await db.LoyaltyPrograms.FirstOrDefaultAsync(p => p.IsActive, ct);
        if (loyaltyProgram == null)
        {
            loyaltyProgram = new LoyaltyProgram
            {
                Name = "AutoResync Rewards",
                Description = "Earn points on every completed automotive repair payment.",
                PointsPerCurrencyUnit = 0.01m,
                CurrencyValuePerPoint = 1.00m,
                MinimumRedeemablePoints = 100,
                IsActive = true
            };
            db.LoyaltyPrograms.Add(loyaltyProgram);
            await db.SaveChangesAsync(ct);
        }

        // 5. Seed 200 Main Repair Job Transactions spread across the past 6 months
        var serviceCatalog = new[]
        {
            ("Oil Change & PMS", "Full Synthetic Oil & Filter Change", 2850m),
            ("Oil Change & PMS", "40,000 km Preventive Maintenance Package", 5400m),
            ("Brake System", "Front & Rear Brake Pad Replacement", 3800m),
            ("Brake System", "Brake Rotor Resurfacing & Fluid Flush", 2600m),
            ("Engine Diagnostics", "OBD-II Computerized Engine Scan & Tune-Up", 1950m),
            ("Engine Diagnostics", "Timing Belt & Water Pump Replacement", 8900m),
            ("Suspension & Steering", "Shock Absorber & Bushings Replacement", 6200m),
            ("Suspension & Steering", "Rack & Pinion Steering Repair", 7400m),
            ("Aircon & Electrical", "A/C Cleaning, Freon Recharge & Compressor Check", 3400m),
            ("Aircon & Electrical", "Alternator & Battery Charging System Repair", 4600m),
            ("Tire & Wheel Alignment", "4-Wheel Camber & Computerized Alignment", 1800m),
            ("Tire & Wheel Alignment", "Tire Mounting, Balancing & Rotation (Set of 4)", 2400m)
        };

        var reportedIssues = new[]
        {
            "Scheduled preventive maintenance and oil change",
            "Squeaking noise when braking at low speed",
            "Check engine warning light illuminated on dashboard",
            "Aircon blowing warm air during afternoon traffic",
            "Steering wheel vibration at highway speeds",
            "Engine knocking sound and reduced fuel efficiency",
            "Uneven front tire wear and pulling to the right",
            "Hard starting in the morning, possible battery or starter issue"
        };

        var paymentMethods = new[] { PaymentMethod.Cash, PaymentMethod.EWallet, PaymentMethod.Card, PaymentMethod.BankTransfer };
        var now = DateTime.UtcNow;
        var pointsEarnedByCustomer = new Dictionary<int, int>();
        var createdCount = 0;

        for (int i = alreadySeeded + 1; i <= transactionCount; i++)
        {
            var jobNumber = $"SEED-RJ-{i:D4}";
            if (await db.RepairJobs.IgnoreQueryFilters().AnyAsync(r => r.JobNumber == jobNumber, ct))
                continue;

            // Spread dates across the past 180 days (weighted slightly toward recent months)
            var daysAgo = rng.Next(0, 180);
            var jobDate = now.AddDays(-daysAgo).AddHours(-rng.Next(0, 10));

            // Pick a vehicle + customer; bias earlier customers for repeat visits
            var customerIndex = i <= 60 ? rng.Next(0, Math.Min(15, customers.Count)) : rng.Next(0, customers.Count);
            var customer = customers[customerIndex];
            var vehicle = vehicles.FirstOrDefault(v => v.CustomerId == customer.Id) ?? vehicles[0];
            var branchId = customer.BranchId;

            // Pick mechanic (prefer same branch if available)
            var branchMechanics = mechanics.Where(m => m.BranchId == branchId).ToList();
            var mechanic = branchMechanics.Count > 0
                ? branchMechanics[rng.Next(branchMechanics.Count)]
                : mechanics[rng.Next(mechanics.Count)];

            // Status distribution (older jobs almost always completed; recent jobs mixed)
            RepairJobStatus status;
            var roll = rng.Next(100);
            if (daysAgo > 14)
            {
                status = roll < 92 ? RepairJobStatus.Completed : (roll < 97 ? RepairJobStatus.Cancelled : RepairJobStatus.OnHold);
            }
            else
            {
                if (roll < 42) status = RepairJobStatus.Completed;
                else if (roll < 62) status = RepairJobStatus.InProgress;
                else if (roll < 75) status = RepairJobStatus.Assigned;
                else if (roll < 86) status = RepairJobStatus.Pending;
                else if (roll < 93) status = RepairJobStatus.AwaitingApproval;
                else if (roll < 97) status = RepairJobStatus.OnHold;
                else status = RepairJobStatus.Cancelled;
            }

            // Pick 1–2 services
            var serviceCount = rng.Next(1, 3);
            var chosenServices = new List<(string Category, string Name, decimal Price)>();
            decimal totalCost = 0m;
            for (int s = 0; s < serviceCount; s++)
            {
                var svc = serviceCatalog[rng.Next(serviceCatalog.Length)];
                chosenServices.Add(svc);
                totalCost += svc.Item3;
            }

            var job = new RepairJob
            {
                BranchId = branchId,
                CustomerId = customer.Id,
                VehicleId = vehicle.Id,
                JobNumber = jobNumber,
                ReportedIssue = reportedIssues[rng.Next(reportedIssues.Length)],
                InspectionNotes = "Standard multi-point inspection completed.",
                Status = status,
                EstimatedCost = totalCost,
                TotalCost = totalCost,
                StartedAt = status != RepairJobStatus.Pending ? jobDate.AddHours(1) : null,
                CompletedAt = status == RepairJobStatus.Completed ? jobDate.AddHours(rng.Next(3, 28)) : null,
                CreatedAt = jobDate
            };

            db.RepairJobs.Add(job);
            await db.SaveChangesAsync(ct);

            // Preserve historical CreatedAt (override audit timestamp for accurate BI trend)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE RepairJobs SET CreatedAt = {jobDate} WHERE Id = {job.Id}", ct);

            // Services
            foreach (var (cat, sName, price) in chosenServices)
            {
                var svcEntity = new RepairJobService
                {
                    RepairJobId = job.Id,
                    ServiceCategory = cat,
                    ServiceName = sName,
                    Quantity = 1,
                    UnitPrice = price,
                    LineTotal = price,
                    CreatedAt = jobDate
                };
                db.RepairJobServices.Add(svcEntity);
            }

            // Mechanic Assignment (for non-pending jobs)
            if (status != RepairJobStatus.Pending)
            {
                db.RepairJobAssignments.Add(new RepairJobAssignment
                {
                    RepairJobId = job.Id,
                    MechanicEmployeeId = mechanic.Id,
                    IsCurrent = true,
                    AssignedAt = jobDate.AddMinutes(30),
                    Notes = "Assigned based on specialization and bay availability."
                });
            }

            // Status History
            db.RepairStatusHistory.Add(new RepairStatusHistory
            {
                RepairJobId = job.Id,
                PreviousStatus = RepairJobStatus.Pending,
                NewStatus = status,
                Remarks = $"Seeded transaction status: {status}",
                ChangedAt = job.CompletedAt ?? jobDate
            });

            // Payment + Receipt for Completed jobs
            if (status == RepairJobStatus.Completed)
            {
                var paidAt = job.CompletedAt ?? jobDate.AddHours(5);
                var payStatus = rng.Next(100) < 95
                    ? PaymentStatus.Completed
                    : (rng.Next(2) == 0 ? PaymentStatus.Voided : PaymentStatus.Refunded);
                var method = paymentMethods[rng.Next(paymentMethods.Length)];

                var payment = new Payment
                {
                    BranchId = branchId,
                    CustomerId = customer.Id,
                    RepairJobId = job.Id,
                    ReferenceNumber = $"SEED-PAY-{i:D4}",
                    Amount = totalCost,
                    PaymentMethod = method,
                    Status = payStatus,
                    PaidAt = paidAt,
                    Notes = "Payment settled upon vehicle release."
                };
                db.Payments.Add(payment);
                await db.SaveChangesAsync(ct);

                db.Receipts.Add(new Receipt
                {
                    PaymentId = payment.Id,
                    ReceiptNumber = $"SEED-RCP-{i:D4}",
                    IssuedAt = paidAt,
                    TotalAmount = totalCost,
                    IsVoided = payStatus != PaymentStatus.Completed
                });

                if (payStatus == PaymentStatus.Completed)
                {
                    var pts = Math.Max(10, (int)Math.Round(totalCost * loyaltyProgram.PointsPerCurrencyUnit));
                    pointsEarnedByCustomer[customer.Id] = pointsEarnedByCustomer.TryGetValue(customer.Id, out var cur) ? cur + pts : pts;
                }

                // ~40% of completed jobs get Customer Feedback (including occasional complaints)
                if (rng.Next(100) < 40)
                {
                    var isComplaint = rng.Next(100) < 12;
                    var rating = isComplaint ? rng.Next(1, 3) : rng.Next(4, 6);
                    db.CustomerFeedback.Add(new CustomerFeedback
                    {
                        BranchId = branchId,
                        CustomerId = customer.Id,
                        RepairJobId = job.Id,
                        ReferenceNumber = $"SEED-FB-{i:D4}",
                        Category = isComplaint ? "Delay / Turnaround" : "Service Quality",
                        IsComplaint = isComplaint,
                        Rating = rating,
                        Subject = isComplaint ? "Wait time was longer than estimated" : "Great repair service and clear explanation",
                        Comments = isComplaint
                            ? "Vehicle release took longer than initially quoted; please improve turnaround updates."
                            : "Mechanic explained the issue clearly and the vehicle runs smoothly after service.",
                        Status = isComplaint ? FeedbackStatus.UnderReview : FeedbackStatus.Resolved,
                        ResolvedAt = isComplaint ? null : paidAt.AddDays(1)
                    });
                }
            }

            await db.SaveChangesAsync(ct);

            // Also update RepairJobServices CreatedAt so BI Service Category graph matches date range
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE RepairJobServices SET CreatedAt = {jobDate} WHERE RepairJobId = {job.Id}", ct);

            createdCount++;
        }

        // 6. Upsert Customer Loyalty Accounts from completed payments
        foreach (var kv in pointsEarnedByCustomer)
        {
            var account = await db.CustomerLoyaltyAccounts
                .FirstOrDefaultAsync(a => a.CustomerId == kv.Key && a.LoyaltyProgramId == loyaltyProgram.Id, ct);
            if (account == null)
            {
                account = new CustomerLoyaltyAccount
                {
                    CustomerId = kv.Key,
                    LoyaltyProgramId = loyaltyProgram.Id,
                    PointsBalance = kv.Value,
                    LifetimePointsEarned = kv.Value,
                    LifetimePointsRedeemed = 0
                };
                db.CustomerLoyaltyAccounts.Add(account);
            }
            else
            {
                account.PointsBalance += kv.Value;
                account.LifetimePointsEarned += kv.Value;
            }
        }
        await db.SaveChangesAsync(ct);

        // 7. Seed ~120 Feedbacks, ~110 Complaints, and ~120 Inquiries
        createdCount += await SeedEngagementDataAsync(db, 120, 110, 120, ct);

        return createdCount;
    }

    public static async Task<int> SeedEngagementDataAsync(
        TenantDbContext db,
        int targetFeedbacks = 120,
        int targetComplaints = 110,
        int targetInquiries = 120,
        CancellationToken ct = default)
    {
        var rng = new Random(20261202);
        var now = DateTime.UtcNow;
        var customers = await db.Customers.IgnoreQueryFilters().Where(c => !c.IsDeleted).ToListAsync(ct);
        if (customers.Count == 0) return 0;

        var completedJobs = await db.RepairJobs.IgnoreQueryFilters()
            .Where(j => !j.IsDeleted && j.Status == RepairJobStatus.Completed)
            .Select(j => new { j.Id, j.CustomerId, j.BranchId })
            .ToListAsync(ct);

        var added = 0;

        // A. Customer Feedbacks (IsComplaint = false) -> up to targetFeedbacks
        var existingFeedbackCount = await db.CustomerFeedback.IgnoreQueryFilters()
            .CountAsync(f => !f.IsComplaint, ct);
        var fbCategories = new[] { "Service Quality", "Staff Courtesy", "Timeliness", "Pricing", "General" };
        var fbSubjects = new[]
        {
            "Fast and reliable maintenance service",
            "Very accommodating front desk and mechanic",
            "Transparent pricing and clear breakdown",
            "Vehicle drives smoothly after tune-up",
            "Clean waiting area and on-time vehicle release",
            "Thorough inspection and honest recommendations"
        };
        var fbComments = new[]
        {
            "The mechanic explained the root cause clearly and finished right on schedule.",
            "Very satisfied with the service quality and friendly customer support.",
            "Pricing was fair and matched the initial estimate. Will definitely return.",
            "Noticeable improvement in engine performance and brake responsiveness.",
            "Appreciate the regular status updates while my vehicle was in the bay."
        };

        var fbNeed = Math.Max(0, targetFeedbacks - existingFeedbackCount);
        for (int i = 1; i <= fbNeed; i++)
        {
            var refNo = $"SEED-FBX-{i:D4}";
            if (await db.CustomerFeedback.IgnoreQueryFilters().AnyAsync(f => f.ReferenceNumber == refNo, ct))
                continue;

            var cust = customers[rng.Next(customers.Count)];
            var custJob = completedJobs.FirstOrDefault(j => j.CustomerId == cust.Id);
            var status = (FeedbackStatus)(1 + (i % 4));
            var created = now.AddDays(-rng.Next(0, 175));

            db.CustomerFeedback.Add(new CustomerFeedback
            {
                BranchId = cust.BranchId,
                CustomerId = cust.Id,
                RepairJobId = custJob?.Id,
                ReferenceNumber = refNo,
                Category = fbCategories[i % fbCategories.Length],
                IsComplaint = false,
                Rating = rng.Next(100) < 65 ? 5 : (rng.Next(100) < 80 ? 4 : 3),
                Subject = fbSubjects[i % fbSubjects.Length],
                Comments = fbComments[i % fbComments.Length],
                Status = status,
                ResolutionNotes = status == FeedbackStatus.Resolved || status == FeedbackStatus.Closed
                    ? "Thanked customer and noted positive feedback for team recognition."
                    : null,
                ResolvedAt = status == FeedbackStatus.Resolved || status == FeedbackStatus.Closed
                    ? created.AddDays(1)
                    : null
            });
            added++;
        }

        // B. Customer Complaints (IsComplaint = true) -> up to targetComplaints
        var existingComplaintCount = await db.CustomerFeedback.IgnoreQueryFilters()
            .CountAsync(f => f.IsComplaint, ct);
        var cmpCategories = new[] { "Delay / Turnaround", "Billing Dispute", "Service Quality", "Vehicle Damage", "Staff Behavior" };
        var cmpSubjects = new[]
        {
            "Vehicle release delayed past promised time",
            "Unexpected additional labor charge on invoice",
            "Recurring squeaking noise after brake service",
            "Aircon still not cold enough after recharge",
            "Lack of status update while awaiting parts",
            "Minor grease smudge left on interior trim"
        };
        var cmpComments = new[]
        {
            "The job took 3 hours longer than the quoted turnaround without proactive SMS updates.",
            "Please clarify the additional parts charge that was not discussed during intake.",
            "Issue reappeared two days after release; requesting a priority re-inspection.",
            "Had to follow up twice to check if the vehicle was ready for pickup.",
            "Service was completed but the interior needed quick wiping before handover."
        };

        var cmpNeed = Math.Max(0, targetComplaints - existingComplaintCount);
        for (int i = 1; i <= cmpNeed; i++)
        {
            var refNo = $"SEED-CMP-{i:D4}";
            if (await db.CustomerFeedback.IgnoreQueryFilters().AnyAsync(f => f.ReferenceNumber == refNo, ct))
                continue;

            var cust = customers[rng.Next(customers.Count)];
            var custJob = completedJobs.FirstOrDefault(j => j.CustomerId == cust.Id);
            var status = (FeedbackStatus)(1 + (i % 4));
            var created = now.AddDays(-rng.Next(0, 175));

            db.CustomerFeedback.Add(new CustomerFeedback
            {
                BranchId = cust.BranchId,
                CustomerId = cust.Id,
                RepairJobId = custJob?.Id,
                ReferenceNumber = refNo,
                Category = cmpCategories[i % cmpCategories.Length],
                IsComplaint = true,
                Rating = rng.Next(1, 3),
                Subject = cmpSubjects[i % cmpSubjects.Length],
                Comments = cmpComments[i % cmpComments.Length],
                Status = status,
                ResolutionNotes = status == FeedbackStatus.Resolved || status == FeedbackStatus.Closed
                    ? "Branch manager contacted customer, resolved concern, and offered complimentary follow-up check."
                    : null,
                ResolvedAt = status == FeedbackStatus.Resolved || status == FeedbackStatus.Closed
                    ? created.AddDays(2)
                    : null
            });
            added++;
        }

        // C. Customer Inquiries -> up to targetInquiries
        var existingInquiryCount = await db.CustomerInquiries.IgnoreQueryFilters().CountAsync(ct);
        var inquirySubjects = new[]
        {
            "PMS Quote Request",
            "Brake Pad Replacement Estimate",
            "Aircon Cleaning & Freon Recharge",
            "Check Engine Light Diagnosis",
            "4-Wheel Alignment & Tire Rotation",
            "Transmission Fluid Change Inquiry",
            "Battery & Alternator Check",
            "Corporate Fleet Maintenance Proposal"
        };
        var inquiryDescriptions = new[]
        {
            "Customer inquired about total estimated cost and turnaround time for scheduled PMS.",
            "Requested quotation for front/rear brake pads and rotor inspection.",
            "Asked for available weekend slot for full aircon cleaning and cabin filter replacement.",
            "Dashboard warning light appeared; customer asking for computerized OBD-II scan fee.",
            "Inquiring about package discounts for returning customers and loyalty points."
        };

        var inqNeed = Math.Max(0, targetInquiries - existingInquiryCount);
        for (int i = 1; i <= inqNeed; i++)
        {
            var refNo = $"SEED-INQX-{i:D4}";
            if (await db.CustomerInquiries.IgnoreQueryFilters().AnyAsync(x => x.ReferenceNumber == refNo, ct))
                continue;

            var cust = customers[rng.Next(customers.Count)];
            var inqStatus = (InquiryStatus)(1 + (i % 4));
            var followedUp = inqStatus == InquiryStatus.InProgress || inqStatus == InquiryStatus.Resolved;
            var followUpCount = followedUp ? rng.Next(1, 4) : 0;

            db.CustomerInquiries.Add(new CustomerInquiry
            {
                BranchId = cust.BranchId,
                CustomerId = inqStatus == InquiryStatus.Resolved ? cust.Id : null,
                ReferenceNumber = refNo,
                ContactName = $"{cust.FirstName} {cust.LastName}".Trim(),
                ContactNumber = cust.ContactNumber,
                ContactEmail = cust.Email,
                Subject = inquirySubjects[i % inquirySubjects.Length],
                Description = inquiryDescriptions[i % inquiryDescriptions.Length],
                Status = inqStatus,
                Remarks = followedUp
                    ? $"[Follow-up #{followUpCount}] Sent detailed service estimate and confirmed preferred schedule."
                    : null,
                FollowUpCount = followUpCount,
                LastFollowedUpAt = followedUp ? now.AddDays(-rng.Next(1, 20)) : null,
                FollowUpDate = inqStatus == InquiryStatus.InProgress ? now.Date.AddDays(rng.Next(1, 7)) : null
            });
            added++;
        }

        await db.SaveChangesAsync(ct);
        return added;
    }
}
