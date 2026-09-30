/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// </summary>
using System;

namespace Adverty5
{
    public enum SupportedPlatform
    {
        Android,
        iOS,
        Other
    }

    [Serializable]
    public struct PlatformSetting
    {
        public SupportedPlatform platform;
        public string apiKey;
    }
}
