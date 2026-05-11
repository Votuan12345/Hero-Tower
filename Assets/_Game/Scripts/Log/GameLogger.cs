using Cysharp.Text;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enhanced, clean logger for Unity projects.
/// Features:
///     Supports runtime logging toggle in all builds
///     Log levels (Info / Warning / Error)
///     Log categories with colors
///     Easy to extend (file / remote logging)
/// </summary>
public static class GameLogger
{
    // --- Settings ---
    /// <summary>
    /// Global toggle for logging at runtime
    /// </summary>
    public static bool EnableLogging { get; set; } = true;

    /// <summary>
    /// Optional category colors; add more categories as needed
    /// </summary>
    private static readonly Dictionary<string, string> CategoryColors = new Dictionary<string, string>
    {
        {"General", "#CCCCCC"},
        {"Addressables", "#77FF88"},
        {"UI", "#88CCFF"},
        {"Pool", "#FFAA44"},
        {"Audio", "#CC99FF"},
        {"System", "#FFFFFF"}
    };

    // --- Public Logging Methods ---
    public static void Log<T>(T message, string category = "General", UnityEngine.Object context = null)
    {
        if (!EnableLogging) return;
        Debug.Log(FormatMessage(category, message), context);
    }

    public static void LogWarning<T>(T message, string category = "General", UnityEngine.Object context = null)
    {
        if (!EnableLogging) return;
        Debug.LogWarning(FormatMessage(category, message), context);
    }

    public static void LogError<T>(T message, string category = "General", UnityEngine.Object context = null)
    {
        if (!EnableLogging) return;
        Debug.LogError(FormatMessage(category, message), context);
    }

    // --- Helpers ---
    private static string FormatMessage<T>(string category, T message)
    {
        using (var sb = ZString.CreateStringBuilder())
        {
            string color = CategoryColors.TryGetValue(category, out var c) ? c : "#CCCCCC";

            sb.Append("<color=");
            sb.Append(color);
            sb.Append(">[");
            sb.Append(category);
            sb.Append("]</color> ");
            sb.Append(message);

            return sb.ToString();
        }
    }


    /// <summary>
    /// Adds or updates a category color at runtime
    /// </summary>
    public static void SetCategoryColor(string category, string hexColor)
    {
        if (string.IsNullOrEmpty(category) || string.IsNullOrEmpty(hexColor)) return;
        CategoryColors[category] = hexColor;
    }

    /// <summary>
    /// Clears all runtime-added categories (keeps default ones)
    /// </summary>
    public static void ResetCategories()
    {
        CategoryColors.Clear();
        CategoryColors["General"] = "#CCCCCC";
        CategoryColors["Addressables"] = "#77FF88";
        CategoryColors["UI"] = "#88CCFF";
        CategoryColors["Pool"] = "#FFAA44";
        CategoryColors["Audio"] = "#CC99FF";
        CategoryColors["System"] = "#FFFFFF";
    }
}
