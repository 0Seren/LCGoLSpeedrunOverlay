using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace LiveSplit.LCGoLSplitter
{
    /// <summary>
    /// Copies the files that get loaded by other processes during injection (the game, and EasyHook's helper process)
    /// out of the LiveSplit folder, so that those processes never hold a lock on the files in the LiveSplit folder.
    /// </summary>
    internal static class InjectionShadowCopy
    {
        private static readonly string[] _searchPatterns = { "*.dll", "*.pdb", "*.config", "EasyHook*Svc.exe" };
        private static readonly string _shadowRoot = Path.Combine(Path.GetTempPath(), "LCGoLSpeedrunOverlay");

        /// <summary>
        /// Gets a directory holding a copy of the injection files found in the source directory.
        /// Each distinct set of files gets its own directory, so a copy that is still locked never blocks a newer one.
        /// </summary>
        /// <param name="sourceDirectory">The directory containing the overlay assembly and its dependencies.</param>
        /// <param name="overlayFileName">The file name of the overlay assembly.</param>
        /// <returns>The directory to inject from.</returns>
        public static string Create(string sourceDirectory, string overlayFileName)
        {
            var files = _searchPatterns
                .SelectMany(pattern => Directory.GetFiles(sourceDirectory, pattern, SearchOption.TopDirectoryOnly))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
                .Select(file => new FileInfo(file))
                .ToList();

            string shadowDirectory = Path.Combine(_shadowRoot, GetFingerprint(files));

            if (!Directory.Exists(shadowDirectory))
            {
                // Copy into a temporary directory first, so a partially copied directory is never injected from.
                string temporaryDirectory = shadowDirectory + "." + Guid.NewGuid().ToString("N");
                Directory.CreateDirectory(temporaryDirectory);

                foreach (var file in files)
                {
                    file.CopyTo(Path.Combine(temporaryDirectory, file.Name));
                }

                Directory.Move(temporaryDirectory, shadowDirectory);
                Debug.WriteLine($"LiveSplit.LCGoLSplitter: Copied injection files to {shadowDirectory}");
            }

            DeleteUnusedCopies(shadowDirectory, overlayFileName);

            return shadowDirectory;
        }

        private static string GetFingerprint(IEnumerable<FileInfo> files)
        {
            var description = new StringBuilder();
            foreach (var file in files)
            {
                description.Append(file.Name.ToLowerInvariant()).Append('|')
                           .Append(file.Length).Append('|')
                           .Append(file.LastWriteTimeUtc.Ticks).Append('\n');
            }

            using (var sha1 = SHA1.Create())
            {
                var hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(description.ToString()));
                return BitConverter.ToString(hash, 0, 8).Replace("-", string.Empty);
            }
        }

        private static void DeleteUnusedCopies(string currentShadowDirectory, string overlayFileName)
        {
            foreach (var directory in Directory.GetDirectories(_shadowRoot))
            {
                if (string.Equals(directory, currentShadowDirectory, StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    // If the overlay can be opened exclusively, no process has this copy loaded.
                    string overlayPath = Path.Combine(directory, overlayFileName);
                    if (File.Exists(overlayPath))
                    {
                        using (File.Open(overlayPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                        {
                        }
                    }

                    Directory.Delete(directory, true);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    // Still in use by a running game. It will be removed on a later run.
                }
            }
        }
    }
}
