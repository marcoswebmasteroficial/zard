using System;
using System.IO;
using System.Security.Cryptography;

namespace ZardLauncher.Services
{
    public class TokenStorageService
    {
        private static readonly string PersistentTokenPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZardLauncher",
            "session.dat");

        private static readonly string RememberedUsernamePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZardLauncher",
            "remembered_username.txt");

        public string SaveTokenToTempFile(string token)
        {
            string fileName = $"zard_auth_{Guid.NewGuid():N}.tmp";
            string path = Path.Combine(Path.GetTempPath(), fileName);

            byte[] plain = System.Text.Encoding.UTF8.GetBytes(token);
            byte[] encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(path, encrypted);

            return path;
        }

        public void SavePersistentToken(string token)
        {
            string? dir = Path.GetDirectoryName(PersistentTokenPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            byte[] plain = System.Text.Encoding.UTF8.GetBytes(token);
            byte[] encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(PersistentTokenPath, encrypted);
        }

        public string? LoadPersistentToken()
        {
            if (!File.Exists(PersistentTokenPath))
                return null;

            try
            {
                byte[] encrypted = File.ReadAllBytes(PersistentTokenPath);
                byte[] plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                return System.Text.Encoding.UTF8.GetString(plain);
            }
            catch
            {
                try { DeletePersistentToken(); }
                catch { }

                return null;
            }
        }

        public void DeletePersistentToken()
        {
            if (File.Exists(PersistentTokenPath))
                File.Delete(PersistentTokenPath);
        }

        public void SaveRememberedUsername(string username)
        {
            string? dir = Path.GetDirectoryName(RememberedUsernamePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(RememberedUsernamePath, username);
        }

        public string? LoadRememberedUsername()
        {
            try
            {
                return File.Exists(RememberedUsernamePath)
                    ? File.ReadAllText(RememberedUsernamePath)
                    : null;
            }
            catch
            {
                return null;
            }
        }

        public void DeleteRememberedUsername()
        {
            if (File.Exists(RememberedUsernamePath))
                File.Delete(RememberedUsernamePath);
        }
    }
}
