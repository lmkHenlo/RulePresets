using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace SbgRulePresets
{
    /// <summary>
    /// Loads and persists numbered presets as small JSON files. A valid previous main file is kept
    /// as a .bak, malformed files are quarantined, and backups are used for recovery when possible.
    /// </summary>
    public sealed class PresetRepository
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Double
        };

        private readonly Action<string> _warn;
        private readonly Func<DateTime> _utcNow;

        public PresetRepository(string filePath, Action<string> warn = null, Func<DateTime> utcNow = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A preset file path is required.", nameof(filePath));
            }

            FilePath = Path.GetFullPath(filePath);
            _warn = warn ?? (_ => { });
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public string FilePath { get; }

        public string BackupPath => FilePath + ".bak";

        public PresetLoadResult Load()
        {
            if (!File.Exists(FilePath))
            {
                if (File.Exists(BackupPath) && TryRead(BackupPath, out var orphanBackup, out var orphanBackupError, out _))
                {
                    _warn("Rule Presets: the main preset file was missing, so the previous backup was restored.");
                    TryRewriteRecoveredFile(orphanBackup, orphanBackupError);
                    return new PresetLoadResult
                    {
                        File = orphanBackup,
                        Status = PresetLoadStatus.RecoveredFromBackup,
                        Message = orphanBackupError
                    };
                }

                return new PresetLoadResult
                {
                    File = RulePresetFile.CreateEmpty(),
                    Status = PresetLoadStatus.MissingFile
                };
            }

            if (!TryRead(FilePath, out var file, out var error, out var unsupportedSchema))
            {
                if (unsupportedSchema)
                {
                    var quarantine = Quarantine("unsupported");
                    _warn("Rule Presets: " + error + " The file was preserved" +
                          (quarantine == null ? "." : " at " + quarantine));
                    return new PresetLoadResult
                    {
                        File = RulePresetFile.CreateEmpty(),
                        Status = PresetLoadStatus.UnsupportedSchemaQuarantined,
                        Message = error
                    };
                }

                _warn("Rule Presets: " + error);
                var corruptPath = Quarantine("corrupt");
                if (corruptPath != null)
                {
                    _warn("Rule Presets: preserved the unreadable file at " + corruptPath);
                }

                string backupError = null;
                if (File.Exists(BackupPath) && TryRead(BackupPath, out var backup, out backupError, out _))
                {
                    _warn("Rule Presets: restored presets from the previous backup after the main file failed validation.");
                    TryRewriteRecoveredFile(backup, backupError);
                    return new PresetLoadResult
                    {
                        File = backup,
                        Status = PresetLoadStatus.RecoveredFromBackup,
                        Message = backupError ?? error
                    };
                }

                if (File.Exists(BackupPath))
                {
                    _warn("Rule Presets: the backup could not be used either: " + backupError);
                }

                return new PresetLoadResult
                {
                    File = RulePresetFile.CreateEmpty(),
                    Status = PresetLoadStatus.CorruptFileQuarantined,
                    Message = error
                };
            }

            return new PresetLoadResult
            {
                File = file,
                Status = PresetLoadStatus.Loaded
            };
        }

        private void TryRewriteRecoveredFile(RulePresetFile recovered, string previousError)
        {
            try
            {
                Save(recovered);
                _warn("Rule Presets: rewrote the recovered presets to the main file and kept the .bak copy.");
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                               exception is NotSupportedException)
            {
                _warn("Rule Presets: recovered presets are available for this session but the main file could not be rewritten: " +
                      exception.Message + (previousError == null ? string.Empty : " (" + previousError + ")"));
            }
        }

        public void Save(RulePresetFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            file.SchemaVersion = PresetConstants.CurrentSchemaVersion;
            PresetNormalizer.Normalize(file);
            var json = JsonConvert.SerializeObject(file, Formatting.Indented, SerializerSettings);
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temporaryPath = FilePath + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, json + Environment.NewLine, Utf8NoBom);

                if (!File.Exists(FilePath))
                {
                    File.Move(temporaryPath, FilePath);
                    return;
                }

                try
                {
                    File.Replace(temporaryPath, FilePath, BackupPath, ignoreMetadataErrors: true);
                }
                catch (PlatformNotSupportedException)
                {
                    ReplaceWithCopyFallback(temporaryPath);
                }
                catch (IOException)
                {
                    // Some Mono file systems do not implement Replace. The copy fallback still keeps
                    // the complete old file as .bak before replacing the main file.
                    ReplaceWithCopyFallback(temporaryPath);
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                    // Keep the original save failure; cleanup is best effort.
                }

                throw;
            }
        }

        public string Quarantine(string reason)
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            var safeReason = string.IsNullOrWhiteSpace(reason) ? "invalid" : reason.Trim();
            var stamp = _utcNow().ToUniversalTime().ToString("yyyyMMdd'T'HHmmssfff'Z'");
            var destination = FilePath + "." + safeReason + "-" + stamp;
            var suffix = 1;
            while (File.Exists(destination))
            {
                destination = FilePath + "." + safeReason + "-" + stamp + "-" + suffix;
                suffix++;
            }

            try
            {
                File.Move(FilePath, destination);
                return destination;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _warn("Rule Presets: could not quarantine the file: " + exception.Message);
                return null;
            }
        }

        private bool TryRead(string path, out RulePresetFile file, out string error, out bool unsupportedSchema)
        {
            file = null;
            error = null;
            unsupportedSchema = false;

            try
            {
                var info = new FileInfo(path);
                if (info.Length > PresetConstants.MaxFileSizeBytes)
                {
                    error = "The preset file is larger than the 1 MiB safety limit.";
                    return false;
                }

                var json = File.ReadAllText(path, Encoding.UTF8);
                var loaded = JsonConvert.DeserializeObject<RulePresetFile>(json, SerializerSettings);
                if (loaded == null)
                {
                    error = "The preset file did not contain a JSON object.";
                    return false;
                }

                if (loaded.SchemaVersion > PresetConstants.CurrentSchemaVersion)
                {
                    unsupportedSchema = true;
                    error = "The preset file uses unsupported schema version " + loaded.SchemaVersion + ".";
                    return false;
                }

                PresetNormalizer.Normalize(loaded);
                file = loaded;
                return true;
            }
            catch (JsonException exception)
            {
                error = "The preset file is not valid preset JSON: " + exception.Message;
                return false;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                               exception is NotSupportedException || exception is DecoderFallbackException)
            {
                error = "The preset file could not be read: " + exception.Message;
                return false;
            }
        }

        private void ReplaceWithCopyFallback(string temporaryPath)
        {
            File.Copy(FilePath, BackupPath, overwrite: true);
            File.Delete(FilePath);
            File.Move(temporaryPath, FilePath);
        }
    }
}
