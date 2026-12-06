using SharpCompress.Archives;

namespace gaseous_server.Classes.Plugins.FileSignatures
{
    /// <summary>
    /// Provides RAR file decompression functionality using SharpCompress library.
    /// </summary>
    public class RarDecompress : IDecompressionPlugin
    {
        /// <inheritdoc/>
        public string Name { get; } = "RAR";

        /// <inheritdoc/>
        public string Extension { get; } = ".rar";

        /// <inheritdoc/>
        public byte[] MagicBytes { get; } = new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07 };

        /// <inheritdoc/>
        public Task DecompressFile(string CompressedFilePath, string OutputDirectory)
        {
            Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.getsignature_decompressing_using_rar);
            try
            {
                using (var archive = SharpCompress.Archives.Rar.RarArchive.OpenArchive(CompressedFilePath))
                {
                    foreach (var entry in archive.Entries.Where(entry => !entry.IsDirectory))
                    {
                        Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.getsignature_extracting_file, new string[] { entry.Key });
                        entry.WriteToDirectory(OutputDirectory);
                    }
                }
            }
            catch (Exception zipEx)
            {
                Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.getsignature_unrar_error, null, zipEx);
                throw;
            }

            return Task.CompletedTask;
        }
    }
}