using System;
using System.Linq;
using System.Text.RegularExpressions;
using Mahyar.Domain.Common;
using Mahyar.Domain.SharedKernel;

namespace Mahyar.Domain.Recitations
{
    public readonly record struct RecitationId(Guid Value)
    {
        public static RecitationId New() => new(Guid.NewGuid());

        public static RecitationId From(Guid value)
        {
            if (value == Guid.Empty)
                throw new ArgumentException("RecitationId cannot be empty.", nameof(value));

            return new RecitationId(value);
        }

        public override string ToString() => Value.ToString();
    }

    /// <summary>
    /// UC-09 — a reciter whose verse-by-verse audio is streamed from another server (OD8). The app keeps no audio
    /// file, only where it is and where it comes from: the rights of a recording stay with its reciter, so the
    /// source and the licence note are required and shown to the user.
    /// The address template holds {surah} and {verse} (or {surah3} and {verse3}, zero-padded to three digits).
    /// </summary>
    public sealed class Recitation : AggregateRoot<RecitationId>
    {
        public const int MaxNameLength = 100;
        public const int MaxUrlLength = 500;
        public const int MaxLicenceLength = 1000;

        public string ReciterName { get; private set; }
        public string UrlTemplate { get; private set; }
        public string SourceName { get; private set; }
        public string SourceUrl { get; private set; }
        public string LicenceNote { get; private set; }
        public bool IsActive { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }

        // EF Core materialisation only.
        private Recitation()
            : base(default)
        {
            ReciterName = null!;
            UrlTemplate = null!;
            SourceName = null!;
            SourceUrl = null!;
            LicenceNote = null!;
        }

        private Recitation(
            RecitationId id, string reciterName, string urlTemplate, string sourceName, string sourceUrl, string licenceNote,
            DateTime createdAtUtc)
            : base(id)
        {
            ReciterName = reciterName;
            UrlTemplate = urlTemplate;
            SourceName = sourceName;
            SourceUrl = sourceUrl;
            LicenceNote = licenceNote;
            IsActive = true;
            CreatedAtUtc = createdAtUtc;
        }

        public static Recitation Register(
            RecitationId id, string reciterName, string urlTemplate, string sourceName, string sourceUrl, string licenceNote,
            DateTime createdAtUtc)
        {
            reciterName = Required(reciterName, MaxNameLength, nameof(reciterName));
            sourceName = Required(sourceName, MaxNameLength, nameof(sourceName));
            licenceNote = Required(licenceNote, MaxLicenceLength, nameof(licenceNote));
            urlTemplate = Required(urlTemplate, MaxUrlLength, nameof(urlTemplate));
            sourceUrl = Required(sourceUrl, MaxUrlLength, nameof(sourceUrl));

            CheckAddress(sourceUrl, nameof(sourceUrl));

            // the placeholders may be in the path or the query only, never in the host or the port
            var authorityEnd = urlTemplate.IndexOf('/', urlTemplate.IndexOf("//", StringComparison.Ordinal) + 2);
            if (authorityEnd < 0 || urlTemplate[..authorityEnd].Contains('{') || urlTemplate[..authorityEnd].Contains('}'))
                throw new ArgumentException("The address template can hold {surah} and {verse} only after the host.", nameof(urlTemplate));

            // filled in with the first and the last verse, the template must be a plain https address
            foreach (var (surah, verse) in new[] { (1, 1), (114, 286) })
            {
                var sample = Fill(urlTemplate, surah, verse);
                if (sample.Contains('{') || sample.Contains('}'))
                    throw new ArgumentException("The address template can only have {surah}, {verse}, {surah3} and {verse3} in it.", nameof(urlTemplate));

                CheckAddress(sample, nameof(urlTemplate));
            }

            if (!Regex.IsMatch(urlTemplate, @"\{surah3?\}") || !Regex.IsMatch(urlTemplate, @"\{verse3?\}"))
                throw new ArgumentException("The address template needs {surah} and {verse} (or {surah3} and {verse3}).", nameof(urlTemplate));

            return new Recitation(id, reciterName, urlTemplate, sourceName, sourceUrl, licenceNote, createdAtUtc);
        }

        /// <summary>The recitation can be taken out of use (for example when the reciter asks) and put back.</summary>
        public void SetActive(bool active) => IsActive = active;

        /// <summary>The address of the audio of one verse.</summary>
        public string AudioUrl(VerseReference verse) => Fill(UrlTemplate, verse.Surah.Value, verse.Verse.Value);

        private static string Fill(string template, int surah, int verse) =>
            template
                .Replace("{surah3}", surah.ToString("000"), StringComparison.Ordinal)
                .Replace("{verse3}", verse.ToString("000"), StringComparison.Ordinal)
                .Replace("{surah}", surah.ToString(), StringComparison.Ordinal)
                .Replace("{verse}", verse.ToString(), StringComparison.Ordinal);

        // https, a named host (not localhost or an IP address), no user name, no other port, no spaces or backslashes
        private static void CheckAddress(string value, string name)
        {
            var bad = value.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\')
                || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !uri.IsDefaultPort
                || uri.HostNameType != UriHostNameType.Dns
                || !uri.Host.Contains('.')
                || uri.IsLoopback
                || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase);

            if (bad)
                throw new ArgumentException("The address must be a plain https address with a public host name.", name);
        }

        private static string Required(string? value, int max, string name)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
                throw new ArgumentException($"{name} is required and can have at most {max} characters.", name);

            return value.Trim();
        }
    }
}
