# BOOK-357 — Public API usage suppression

## Scope

The proof of concept uses ReSharper's `IUsageInspectionsSuppressor`, the same SDK extension point used by the Unity support plugin in its 253 branch. It returns the default implicit-use kind flags for each externally accessible public declaration in a managed library project. This is intended to reproduce the usage-inspection effect of `PublicAPI` without adding an attribute or propagating implicit usage to non-public members.

It does not change the existing member-order inspection, inspection severities, source attributes, or project dependencies.

All managed library projects are treated alike, including Unity-generated library projects. An explicit per-project setting is not implemented in this proof of concept.

## Manual verification

1. Build and pack the existing plugin using the instructions in ReadMe.txt, then install it in ReSharper 2025.3.1. If the package is already installed, uninstall the old package first or increase its package version locally.
2. Create a separate C# class library targeting .NET 8 or newer (so C# 11 file-local types are available). Copy the following code to a single file. Do not add JetBrains.Annotations or suppressions. Keep another source file in the project.
3. With the plugin disabled, enable solution-wide analysis and set the non-private usage inspections and Type can be made file-local to Warning. Record the highlights. Enable the plugin, restart ReSharper if necessary, and repeat the analysis. Also repeat with solution-wide analysis disabled and simplified global usage checking enabled.
4. Check that warnings about publicly exposed types and members disappear while applicable warnings on internal, protected and private declarations remain. Check that unrelated inspections and the member-order inspection continue to work. A public member of an internal type is not an external API.
5. Repeat in an executable project (add an entry point): the new suppressor should not alter its inspections. Unity-generated projects with library output should behave like other library projects.

```csharp
namespace PublicApiTest
{
    public class PublicApi
    {
        public int PublicProperty { get; set; }
        internal int InternalProperty { get; set; }
        private int PrivateProperty { get; set; }

        public event System.Action PublicEvent;
        internal event System.Action InternalEvent;

        public int PublicField;
        internal int InternalField;
        private int PrivateField;

        public PublicApi() { }

        public int PublicMethod(int Value) => 42;
        internal int InternalMethod(int Value) => 42;
        protected int ProtectedMethod(int Value) => 42;
        private int PrivateMethod(int Value) => 42;

        public virtual void PublicVirtualMethod() { }
        internal virtual void InternalVirtualMethod() { }

        public class PublicNestedType { }
        internal class InternalNestedType { }
    }

    public class PublicUnusedType { }

    public class PublicFileLocalCandidate
    {
        public int GetValue() => 42;
    }

    internal class InternalFileLocalCandidate
    {
        public int GetValue() => 42;
    }

    internal class InternalType
    {
        public void PublicButNotExported() { }
        internal void InternalMethod() { }

        public class PublicNestedButNotExported { }
    }

    internal class Consumer
    {
        internal int GetValue() => new PublicFileLocalCandidate().GetValue() + new InternalFileLocalCandidate().GetValue();
    }
}
```

## Acceptance checks

Compare the complete set of enabled non-private Warning inspections before and after installing the plugin, including unused types and members, unused parameters/return values, unassigned or non-accessed fields, events never subscribed to, reduced accessibility, static/virtual/sealed suggestions, and Type can be made file-local (`MemberCanBeFileLocal`). Some inspections may require additional examples or actual in-solution usages to trigger.

If an inspection still reports a public declaration, record its inspection ID and compare the behavior with a real `[PublicAPI]` annotation in a temporary copy of the test project. The implicit-use extension point may not be consulted by every inspection. The proof of concept is not considered verified until tested in ReSharper.

## Temporary diagnostics

In a class library with unused public warnings enabled, add a new file containing:

```csharp
public class PublicApiUsageProbe
{
    public void PublicApiUsageProbeMember() { }
}
```

Rebuild, repack and reinstall the plugin, then restart Visual Studio with ReSharper logging enabled (e.g. `devenv.exe /ReSharper.LogFile /ReSharper.LogLevel INFO`). Open the probe file and wait for its inspections to complete. Search the current logs under `%TEMP%\\JetLogs` for `BOOK-357:`. The messages distinguish component construction, first invocation, the probe reaching the filter, rejected filters, and returning flags. Also check the same declarations with actual PublicAPI attributes separately, if the returned flags do not suppress the warnings. Remove the temporary diagnostics once the failing stage is identified.
