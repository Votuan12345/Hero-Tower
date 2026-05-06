using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;

/// <summary>
/// Base utility class for saving/loading JSON data with optional Base64 encoding and MD5 checksum.
/// Can be reused in multiple Unity projects.
/// </summary>
public static class JsonDataHandler
{
    // Ensure directory exists
    private static void EnsureDirectory(string filePath)
    {
        string dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    // ==========================
    // Plain JSON
    // ==========================
    public static void SavePlain<T>(T data, string filePath)
    {
        EnsureDirectory(filePath);
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(filePath, json);
    }

    public static T LoadPlain<T>(string filePath)
    {
        if (!File.Exists(filePath)) return default;
        string json = File.ReadAllText(filePath);
        return JsonUtility.FromJson<T>(json);
    }

    // ==========================
    // Base64 + optional checksum
    // ==========================
    public static void SaveBase64<T>(T data, string filePath, bool useChecksum = true)
    {
        EnsureDirectory(filePath);
        string json = JsonUtility.ToJson(data, true);
        string combined = useChecksum ? ComputeChecksum(json) + "|" + json : json;
        string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(combined));
        File.WriteAllText(filePath, base64);
    }

    public static T LoadBase64<T>(string filePath, bool useChecksum = true)
    {
        if (!File.Exists(filePath)) return default;

        try
        {
            string base64 = File.ReadAllText(filePath);
            string combined = Encoding.UTF8.GetString(Convert.FromBase64String(base64));

            if (useChecksum)
            {
                string[] parts = combined.Split('|', 2);
                if (parts.Length != 2)
                {
                    GameLogger.LogWarning("Save file corrupted: checksum missing.");
                    return default;
                }

                string checksum = parts[0];
                string json = parts[1];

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
            GameLogger.LogError($"Failed to load Base64 data: {e}");
            return default;
        }
    }

    // ==========================
    // Compute MD5 checksum
    // ==========================
    private static string ComputeChecksum(string input)
    {
        using (var md5 = MD5.Create())
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = md5.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }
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
