using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Mahyar.Application.Tests.Architecture
{
    /// <summary>
    /// ADR-004 architecture tests (points 2 and 6). They read the project files as XML at run time,
    /// so this project needs no reference to the projects it checks.
    /// </summary>
    public sealed class ProjectReferenceRulesTests
    {
        // ADR-004 point 2 (decision D29). Projects not listed here are not checked.
        private static readonly IReadOnlyDictionary<string, string[]> AllowedProjectReferences =
            new Dictionary<string, string[]>
            {
                ["Mahyar.Domain"] = Array.Empty<string>(),
                ["Mahyar.Application"] = new[] { "Mahyar.Domain" },
                ["Mahyar.Persistence"] = new[] { "Mahyar.Application", "Mahyar.Domain" },
                ["Mahyar.Infrastructure"] = new[] { "Mahyar.Application", "Mahyar.Domain" },
                ["Mahyar.Api"] = new[] { "Mahyar.Application", "Mahyar.Infrastructure", "Mahyar.Persistence" },
                ["Mahyar.Domain.Tests"] = new[] { "Mahyar.Domain" },
                ["Mahyar.Application.Tests"] = new[] { "Mahyar.Application", "Mahyar.Domain" },
            };

        // ADR-004 point 2: Mahyar.Application has no reference to EF Core, ASP.NET Core or Identity.
        private static readonly string[] ForbiddenApplicationPackagePrefixes =
        {
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "Microsoft.Extensions.Identity",
        };

        private const string RootMarker = "MahyarApp.sln";
        private const string AllowedInternalsVisibleTo = "Mahyar.Domain.Tests";

        // Built from two literals so that this file does not itself contain the forbidden text.
        private const string ForbiddenAssemblyAttribute = "[assembly: " + "InternalsVisibleTo";

        [Fact]
        public void ProjectReferencesFollowAdr004Table()
        {
            var root = FindRepositoryRoot();
            var projects = ProjectFiles(root);
            var violations = new List<string>();

            foreach (var (project, allowed) in AllowedProjectReferences)
            {
                var path = projects.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == project);
                if (path is null)
                {
                    violations.Add($"{project} project file was not found (ADR-004).");
                    continue;
                }

                foreach (var reference in ProjectReferenceNames(XDocument.Load(path)))
                {
                    if (!allowed.Contains(reference))
                        violations.Add($"{project} must not reference {reference} (ADR-004).");
                }
            }

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }

        [Fact]
        public void DomainHasNoPackageOrFrameworkReferences()
        {
            var doc = LoadProject(FindRepositoryRoot(), "Mahyar.Domain");

            var found = Names(doc.Descendants("PackageReference"))
                .Concat(Names(doc.Descendants("FrameworkReference")))
                .ToList();

            Assert.True(found.Count == 0,
                "Mahyar.Domain must not have package or framework references (ADR-004): " + string.Join(", ", found));
        }

        [Fact]
        public void ApplicationHasNoEfCoreAspNetCoreOrIdentityReferences()
        {
            var doc = LoadProject(FindRepositoryRoot(), "Mahyar.Application");

            var forbiddenPackages = Names(doc.Descendants("PackageReference"))
                .Where(name => ForbiddenApplicationPackagePrefixes
                    .Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));

            var forbiddenFrameworks = Names(doc.Descendants("FrameworkReference"))
                .Where(name => name == "Microsoft.AspNetCore.App");

            var found = forbiddenPackages.Concat(forbiddenFrameworks).ToList();

            Assert.True(found.Count == 0,
                "Mahyar.Application must not reference EF Core, ASP.NET Core or Identity (ADR-004): " + string.Join(", ", found));
        }

        [Fact]
        public void OnlyDomainTestsMayReceiveInternalsVisibleTo()
        {
            var root = FindRepositoryRoot();
            var violations = new List<string>();

            foreach (var project in ProjectFiles(root))
            {
                var projectName = Path.GetFileNameWithoutExtension(project);
                var isDomainProject = projectName == "Mahyar.Domain";

                foreach (var item in XDocument.Load(project).Descendants("InternalsVisibleTo"))
                {
                    var include = IncludeOf(item);
                    if (!isDomainProject || include != AllowedInternalsVisibleTo)
                        violations.Add($"{projectName} must not grant InternalsVisibleTo to '{include}' (ADR-004).");
                }
            }

            foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                         .Where(p => !IsInExcludedFolder(root, p, "bin", "obj", "Documentations")))
            {
                if (File.ReadAllText(file).Contains(ForbiddenAssemblyAttribute, StringComparison.Ordinal))
                    violations.Add($"{Path.GetRelativePath(root, file)} contains an InternalsVisibleTo assembly attribute (ADR-004).");
            }

            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }

        private static string FindRepositoryRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, RootMarker)))
                    return dir.FullName;

                dir = dir.Parent;
            }

            throw new InvalidOperationException(
                $"Repository root not found: no {RootMarker} above {AppContext.BaseDirectory}.");
        }

        private static List<string> ProjectFiles(string root) =>
            Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
                .Where(p => !IsInExcludedFolder(root, p, "bin", "obj"))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

        private static XDocument LoadProject(string root, string projectName)
        {
            var path = ProjectFiles(root).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == projectName);
            Assert.True(path is not null, $"{projectName}.csproj was not found under {root} (ADR-004).");

            return XDocument.Load(path!);
        }

        private static IEnumerable<string> ProjectReferenceNames(XDocument doc) =>
            Names(doc.Descendants("ProjectReference"))
                .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')));

        private static IEnumerable<string> Names(IEnumerable<XElement> elements) =>
            elements.Select(IncludeOf);

        private static string IncludeOf(XElement element) =>
            element.Attribute("Include")?.Value ?? string.Empty;

        private static bool IsInExcludedFolder(string root, string path, params string[] folders)
        {
            var parts = Path.GetRelativePath(root, path)
                .Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);

            // Only folders count, not the file name itself.
            return parts.Take(parts.Length - 1).Any(part => folders.Contains(part, StringComparer.OrdinalIgnoreCase));
        }
    }
}
