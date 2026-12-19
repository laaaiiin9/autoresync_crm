using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AutoResync.DTOs.Auth;

namespace AutoResync.Services.Session
{
    public sealed class SavedSessionToken
    {
        public string Email { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime SavedAtUtc { get; set; }
    }

    public sealed class OfflineUserProfile
    {
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public AuthResponseDto Session { get; set; }
        public DateTime CachedAtUtc { get; set; }
    }

    /// <summary>
    /// Stores remembered session tokens (never plain-text passwords) encrypted with Windows DPAPI
    /// (CryptProtectData / CryptUnprotectData, CurrentUser scope) with zero extra NuGet dependencies
    /// across both .NET Framework 4.8 and .NET 10.
    /// </summary>
    public static class SecureTokenStore
    {
        private static readonly string TokenFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoResync",
            "session.dat");

        private static readonly string OfflineProfilesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoResync",
            "offline_profiles.dat");

        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AutoResync.Desktop.DPAPI.v1");

        private static string HashOfflineCredential(string email, string password)
        {
            string normalized = ((email ?? string.Empty).Trim().ToLowerInvariant()) + "|" + (password ?? string.Empty);
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized));
                return Convert.ToBase64String(hash);
            }
        }

        public static void SaveOfflineProfile(AuthResponseDto session, string password)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.Email)) return;
            string hash = HashOfflineCredential(session.Email, password);
            if (AutoResync.Services.Sync.LocalSqlOfflineStore.SaveOfflineSession(session, hash))
            {
                return;
            }
            try
            {
                string dir = Path.GetDirectoryName(OfflineProfilesPath);
                if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

                List<OfflineUserProfile> profiles = LoadOfflineProfiles();
                profiles.RemoveAll(p => string.Equals(p.Email, session.Email, StringComparison.OrdinalIgnoreCase));
                profiles.Add(new OfflineUserProfile
                {
                    Email = session.Email.Trim(),
                    PasswordHash = hash,
                    Session = session,
                    CachedAtUtc = DateTime.UtcNow
                });

                byte[] plain = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(profiles));
                File.WriteAllBytes(OfflineProfilesPath, ProtectCurrentUser(plain));
            }
            catch
            {
                // Non-fatal
            }
        }

        public static AuthResponseDto TryOfflineLogin(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return null;
            string expectedHash = HashOfflineCredential(email, password);
            AuthResponseDto sqlMatch = AutoResync.Services.Sync.LocalSqlOfflineStore.TryOfflineLogin(email, expectedHash);
            if (sqlMatch != null) return sqlMatch;

            try
            {
                List<OfflineUserProfile> profiles = LoadOfflineProfiles();
                OfflineUserProfile match = profiles.FirstOrDefault(p =>
                    string.Equals(p.Email, email.Trim(), StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(p.PasswordHash, expectedHash, StringComparison.Ordinal));
                return match != null ? match.Session : null;
            }
            catch
            {
                return null;
            }
        }

        private static List<OfflineUserProfile> LoadOfflineProfiles()
        {
            try
            {
                if (!File.Exists(OfflineProfilesPath)) return new List<OfflineUserProfile>();
                byte[] cipher = File.ReadAllBytes(OfflineProfilesPath);
                if (cipher == null || cipher.Length == 0) return new List<OfflineUserProfile>();
                byte[] plain = UnprotectCurrentUser(cipher);
                return JsonSerializer.Deserialize<List<OfflineUserProfile>>(Encoding.UTF8.GetString(plain))
                    ?? new List<OfflineUserProfile>();
            }
            catch
            {
                return new List<OfflineUserProfile>();
            }
        }

        public static void Save(string email, string accessToken, string refreshToken)
        {
            try
            {
                string dir = Path.GetDirectoryName(TokenFilePath);
                if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

                var payload = new SavedSessionToken
                {
                    Email = (email ?? string.Empty).Trim(),
                    AccessToken = accessToken ?? string.Empty,
                    RefreshToken = refreshToken ?? string.Empty,
                    SavedAtUtc = DateTime.UtcNow
                };

                byte[] plain = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
                byte[] cipher = ProtectCurrentUser(plain);
                File.WriteAllBytes(TokenFilePath, cipher);
            }
            catch
            {
                // Non-fatal: login still succeeds in-memory
            }
        }

        public static SavedSessionToken Load()
        {
            try
            {
                if (!File.Exists(TokenFilePath)) return null;
                byte[] cipher = File.ReadAllBytes(TokenFilePath);
                if (cipher == null || cipher.Length == 0) return null;

                byte[] plain = UnprotectCurrentUser(cipher);
                string json = Encoding.UTF8.GetString(plain);
                return JsonSerializer.Deserialize<SavedSessionToken>(json);
            }
            catch
            {
                Clear();
                return null;
            }
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(TokenFilePath))
                {
                    File.Delete(TokenFilePath);
                }
            }
            catch
            {
            }
        }

        #region Win32 DPAPI (crypt32.dll)

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DATA_BLOB
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DATA_BLOB pDataIn,
            string szDataDescr,
            ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DATA_BLOB pDataIn,
            IntPtr ppszDataDescr,
            ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DATA_BLOB pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static byte[] ProtectCurrentUser(byte[] plain)
        {
            DATA_BLOB inBlob = CreateBlob(plain);
            DATA_BLOB entropyBlob = CreateBlob(Entropy);
            DATA_BLOB outBlob = default(DATA_BLOB);
            try
            {
                if (!CryptProtectData(ref inBlob, "AutoResyncSession", ref entropyBlob, IntPtr.Zero, IntPtr.Zero, 0, out outBlob))
                    throw new InvalidOperationException("DPAPI CryptProtectData failed.");

                byte[] result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return result;
            }
            finally
            {
                FreeHGlobal(inBlob);
                FreeHGlobal(entropyBlob);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }

        private static byte[] UnprotectCurrentUser(byte[] cipher)
        {
            DATA_BLOB inBlob = CreateBlob(cipher);
            DATA_BLOB entropyBlob = CreateBlob(Entropy);
            DATA_BLOB outBlob = default(DATA_BLOB);
            try
            {
                if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, 0, out outBlob))
                    throw new InvalidOperationException("DPAPI CryptUnprotectData failed.");

                byte[] result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return result;
            }
            finally
            {
                FreeHGlobal(inBlob);
                FreeHGlobal(entropyBlob);
                if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
            }
        }

        private static DATA_BLOB CreateBlob(byte[] bytes)
        {
            IntPtr ptr = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, ptr, bytes.Length);
            return new DATA_BLOB { cbData = bytes.Length, pbData = ptr };
        }

        private static void FreeHGlobal(DATA_BLOB blob)
        {
            if (blob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(blob.pbData);
        }

        #endregion
    }
}
