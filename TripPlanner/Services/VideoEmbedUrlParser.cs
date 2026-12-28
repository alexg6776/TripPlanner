using System.Text.RegularExpressions;

namespace TripPlanner.Services
{
    public static partial class VideoEmbedUrlParser
    {
        private const string InvalidUrlError =
            "URL invalid. Introdu un link valid de YouTube (youtube.com, youtu.be) sau Vimeo (vimeo.com).";

        [GeneratedRegex(@"^[A-Za-z0-9_-]{6,20}$")]
        private static partial Regex YouTubeIdRegex();

        [GeneratedRegex(@"^[0-9]{1,20}$")]
        private static partial Regex VimeoIdRegex();

        public static bool TryNormalizeEmbedUrl(
            string? inputUrl,
            out string? embedUrl,
            out string? errorMessage)
        {
            embedUrl = null;

            var trimmed = inputUrl?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                errorMessage = "Introdu un link de YouTube sau Vimeo.";
                return false;
            }

            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                errorMessage = InvalidUrlError;
                return false;
            }

            var host = uri.Host.ToLowerInvariant();
            var segments = uri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (IsYouTubeShortHost(host))
            {
                if (segments.Length >= 1 && TryBuildYouTubeEmbed(segments[0], out embedUrl))
                {
                    errorMessage = null;
                    return true;
                }

                errorMessage = InvalidUrlError;
                return false;
            }

            if (IsYouTubeHost(host))
            {
                var videoId = ExtractYouTubeId(uri, segments);
                if (TryBuildYouTubeEmbed(videoId, out embedUrl))
                {
                    errorMessage = null;
                    return true;
                }

                errorMessage = InvalidUrlError;
                return false;
            }

            if (host == "player.vimeo.com")
            {
                if (segments.Length >= 2 &&
                    segments[0].Equals("video", StringComparison.OrdinalIgnoreCase) &&
                    TryBuildVimeoEmbed(segments[1], out embedUrl))
                {
                    errorMessage = null;
                    return true;
                }

                errorMessage = InvalidUrlError;
                return false;
            }

            if (host is "vimeo.com" or "www.vimeo.com")
            {
                var candidate = segments.Length > 0 ? segments[^1] : null;
                if (TryBuildVimeoEmbed(candidate, out embedUrl))
                {
                    errorMessage = null;
                    return true;
                }

                errorMessage = InvalidUrlError;
                return false;
            }

            errorMessage = InvalidUrlError;
            return false;
        }

        private static bool IsYouTubeShortHost(string host) =>
            host is "youtu.be" or "www.youtu.be";

        private static bool IsYouTubeHost(string host) =>
            host is "youtube.com" or "www.youtube.com" or "m.youtube.com"
                or "youtube-nocookie.com" or "www.youtube-nocookie.com";

        private static string? ExtractYouTubeId(Uri uri, string[] segments)
        {
            if (segments.Length == 0 || segments[0].Equals("watch", StringComparison.OrdinalIgnoreCase))
            {
                return GetQueryParameter(uri.Query, "v");
            }

            if (segments.Length >= 2 &&
                (segments[0].Equals("embed", StringComparison.OrdinalIgnoreCase) ||
                 segments[0].Equals("shorts", StringComparison.OrdinalIgnoreCase) ||
                 segments[0].Equals("live", StringComparison.OrdinalIgnoreCase)))
            {
                return segments[1];
            }

            return null;
        }

        private static string? GetQueryParameter(string query, string key)
        {
            if (string.IsNullOrEmpty(query))
            {
                return null;
            }

            var pairs = query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in pairs)
            {
                var parts = pair.Split('=', 2);
                if (parts.Length == 2 && parts[0].Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(parts[1]);
                }
            }

            return null;
        }

        private static bool TryBuildYouTubeEmbed(string? videoId, out string? embedUrl)
        {
            if (!string.IsNullOrWhiteSpace(videoId) && YouTubeIdRegex().IsMatch(videoId))
            {
                embedUrl = $"https://www.youtube.com/embed/{videoId}";
                return embedUrl.Length <= 500;
            }

            embedUrl = null;
            return false;
        }

        private static bool TryBuildVimeoEmbed(string? videoId, out string? embedUrl)
        {
            if (!string.IsNullOrWhiteSpace(videoId) && VimeoIdRegex().IsMatch(videoId))
            {
                embedUrl = $"https://player.vimeo.com/video/{videoId}";
                return embedUrl.Length <= 500;
            }

            embedUrl = null;
            return false;
        }
    }
}
