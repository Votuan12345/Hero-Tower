using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;

/// <summary>
/// Compression mode for Save operations.
/// None   : Never compress.
/// Auto   : Compress only if JSON size exceeds CompressionThreshold.
/// Always : Always compress regardless of size.
/// </summary>
public enum SaveCompressionMode { None, Auto, Always }

/// <summary>
/// Base utility class for saving/loading JSON data with optional Base64 encoding,
/// SHA256 checksum, GZip compression, and atomic safe-write.
/// Can be reused in multiple Unity projects.
///
/// Usage in DataManager.Awake():
///     JsonDataHandler.DefaultCompression   = SaveCompressionMode.Auto;
///     JsonDataHandler.CompressionThreshold = 8192; // 8 KB
/// </summary>
public static class JsonDataHandler
{
    // ==========================
    // Global Compression Config
    // ==========================

    /// <summary>Default compression mode used when no override is passed.</summary>
    public static SaveCompressionMode DefaultCompression = SaveCompressionMode.Auto;

    /// <summary>
    /// Byte threshold for Auto mode.
    /// JSON strings larger than this value will be compressed.
    /// Default: 8192 (8 KB)
    /// </summary>
    public static int CompressionThreshold = 8192;

    // ==========================
    // Global Pretty Print Config
    // ==========================

    /// <summary>
    /// Controls JSON formatting.
    /// Defaults to true in Editor (human-readable), false in builds (compact).
    /// Can be overridden manually at runtime if needed.
    /// </summary>
#if UNITY_EDITOR
    public static bool PrettyPrint = true;
#else
    public static bool PrettyPrint = false;
#endif

    // Prefix written into the file so Load can auto-detect compression.
    // "C|" = compressed, "R|" = raw (not compressed)
    private const string PREFIX_COMPRESSED = "C|";
    private const string PREFIX_RAW        = "R|";

    // ==========================
    // Directory Helper
    // ==========================

    private static void EnsureDirectory(string filePath)
    {
        string dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    // ==========================
    // Safe Write Helper
    // ==========================

    /// <summary>
    /// Writes content to a .tmp file first, then replaces the target file atomically.
    /// Prevents save corruption if the app crashes mid-write.
    /// </summary>
    private static void SafeWriteText(string filePath, string content)
    {
        string tempPath = filePath + ".tmp";
        File.WriteAllText(tempPath, content);
        if (File.Exists(filePath))
            File.Delete(filePath);
        File.Move(tempPath, filePath);
    }

    // ==========================
    // Plain JSON
    // ==========================

    public static void SavePlain<T>(T data, string filePath)
    {
        try
        {
            EnsureDirectory(filePath);
            SafeWriteText(filePath, JsonUtility.ToJson(data, PrettyPrint));
        }
        catch (Exception e)
        {
            GameLogger.LogError($"Failed to save plain data ({filePath}): {e}");
        }
    }

    public static T LoadPlain<T>(string filePath)
    {
        if (!File.Exists(filePath)) return default;
        try
        {
            return JsonUtility.FromJson<T>(File.ReadAllText(filePath));
        }
        catch (Exception e)
        {
            GameLogger.LogError($"Failed to load plain data ({filePath}): {e}");
            return default;
        }
    }

    // ==========================
    // Base64 + Checksum + optional Compression
    // ==========================

    /// <summary>
    /// Save data as Base64 with optional checksum and compression.
    /// </summary>
    /// <param name="compression">
    /// Override compression mode for this call.
    /// Pass null (default) to use JsonDataHandler.DefaultCompression.
    /// </param>
    public static void SaveBase64<T>(T data, string filePath,
        bool useChecksum = true,
        SaveCompressionMode? compression = null)
    {
        try
        {
            EnsureDirectory(filePath);

            string json     = JsonUtility.ToJson(data, PrettyPrint);
            string combined = useChecksum ? ComputeChecksum(json) + "|" + json : json;

            byte[] rawBytes   = Encoding.UTF8.GetBytes(combined);
            bool   doCompress = ShouldCompress(rawBytes.Length, compression);

            string prefix;
            byte[] finalBytes;

            if (doCompress)
            {
                prefix     = PREFIX_COMPRESSED;
                finalBytes = Compress(rawBytes);
            }
            else
            {
                prefix     = PREFIX_RAW;
                finalBytes = rawBytes;
            }

            // Safe-write: .tmp → replace original
            SafeWriteText(filePath, prefix + Convert.ToBase64String(finalBytes));
        }
        catch (Exception e)
        {
            GameLogger.LogError($"Failed to save Base64 data ({filePath}): {e}");
        }
    }

    /// <summary>
    /// Load data saved by SaveBase64.
    /// Automatically detects whether the file is compressed via the C|/R| prefix —
    /// callers do not need to specify compression mode.
    /// </summary>
    public static T LoadBase64<T>(string filePath, bool useChecksum = true)
    {
        if (!File.Exists(filePath)) return default;

        try
        {
            string raw = File.ReadAllText(filePath);

            // --- Detect compression via prefix ---
            byte[] bytes;

            if (raw.StartsWith(PREFIX_COMPRESSED))
            {
                byte[] compressed = Convert.FromBase64String(raw.Substring(PREFIX_COMPRESSED.Length));
                bytes = Decompress(compressed);
            }
            else if (raw.StartsWith(PREFIX_RAW))
            {
                bytes = Convert.FromBase64String(raw.Substring(PREFIX_RAW.Length));
            }
            else
            {
                // Legacy file saved before compression support — treat as raw Base64
                bytes = Convert.FromBase64String(raw);
            }

            string combined = Encoding.UTF8.GetString(bytes);

            // --- Checksum ---
            if (useChecksum)
            {
                string[] parts = combined.Split('|', 2);
                if (parts.Length != 2)
                {
                    GameLogger.LogWarning("Save file corrupted: checksum missing.");
                    return default;
                }

                string checksum = parts[0];
                string json     = parts[1];

                if (checksum != ComputeChecksum(json))
                {
                    GameLogger.LogWarning("Save file checksum mismatch! Possible tampering.");
                    return default;
                }

                return JsonUtility.FromJson<T>(json);
            }
            else
            {
                return JsonUtility.FromJson<T>(combined);
            }
        }
        catch (Exception e)
        {
            GameLogger.LogError($"Failed to load Base64 data ({filePath}): {e}");
            return default;
        }
    }

    // ==========================
    // Compression Logic
    // ==========================

    /// <summary>
    /// Decide whether to compress based on mode (override or global) and data size.
    /// </summary>
    private static bool ShouldCompress(int byteLength, SaveCompressionMode? overrideMode)
    {
        SaveCompressionMode mode = overrideMode ?? DefaultCompression;

        return mode switch
        {
            SaveCompressionMode.Always => true,
            SaveCompressionMode.None   => false,
            SaveCompressionMode.Auto   => byteLength >= CompressionThreshold,
            _                          => false
        };
    }

    private static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal))
            gzip.Write(data, 0, data.Length);
        return output.ToArray();
    }

    private static byte[] Decompress(byte[] data)
    {
        using var input  = new MemoryStream(data);
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(input, System.IO.Compression.CompressionMode.Decompress))
            gzip.CopyTo(output);
        return output.ToArray();
    }

    // ==========================
    // SHA256 Checksum
    // ==========================

    private static string ComputeChecksum(string input)
    {
        using var sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    // ==========================
    // Delete Data
    // ==========================

    public static void DeleteData(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                GameLogger.Log($"Deleted data file: {filePath}");
            }
            else
            {
                GameLogger.LogWarning($"DeleteData: File not found at {filePath}");
            }
        }
        catch (Exception e)
        {
            GameLogger.LogError($"Failed to delete data file ({filePath}): {e}");
        }
    }
}