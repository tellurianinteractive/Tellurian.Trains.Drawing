namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>What an import from the Module Registry took in: the numbers of standards, end profiles and localities, and the problems reading its answer.</summary>
public sealed record ModuleRegistryImport(int Standards, int EndProfiles, int Localities, IReadOnlyList<ImportProblem> Problems);
