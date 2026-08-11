
using System.IO;
using Installer.Config;

namespace Installer.Helpers
{
    public static class FileHelper
    {
        public static void MoveFromTempToFinal(string destinationPath)
        {
            string source = AppConfig.TempDirectory;

            if (!Directory.Exists(source))
                throw new DirectoryNotFoundException($"Pasta temporária não encontrada: {source}");


            if (!Directory.Exists(destinationPath))
                Directory.CreateDirectory(destinationPath);


            foreach (string dirPath in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
 
                string relativePath = Path.GetRelativePath(source, dirPath);
                string targetDir = Path.Combine(destinationPath, relativePath);

                if (!Directory.Exists(targetDir))
                    Directory.CreateDirectory(targetDir);
            }

            foreach (string filePath in Directory.GetFiles(source, "*.*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(source, filePath);
                string targetFilePath = Path.Combine(destinationPath, relativePath);

                File.Copy(filePath, targetFilePath, true);
            }

            try
            {
                if (Directory.Exists(source))
                    Directory.Delete(source, true);
            }
            catch (IOException)
            {
      
            }
        }
    }
}