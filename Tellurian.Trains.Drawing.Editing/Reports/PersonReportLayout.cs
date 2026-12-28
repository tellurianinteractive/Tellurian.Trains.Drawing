namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>
/// Divides the report of modules by responsible person into A4 pages in portrait: as many persons on each page as fit, in order, but never
/// a person on two pages. A person with more modules than a page holds gets a page of its own, written smaller. The measures
/// are millimetres on paper; the page is shown and printed with the same ones.
/// </summary>
public static class PersonReportLayout
{
    public const double PageWidth = 210, PageHeight = 297;

    /// <summary>The empty edge of the page.</summary>
    public const double Margin = 15;

    /// <summary>The report's title, with the layout under it, at the top of every page.</summary>
    public const double TitleHeight = 18;

    /// <summary>The page number at the bottom of every page.</summary>
    public const double FooterHeight = 7;

    /// <summary>The headings of the columns, below the title.</summary>
    public const double ColumnHeadingHeight = 6;

    /// <summary>The line with a person's name, with the space above it.</summary>
    public const double PersonHeight = 10;

    /// <summary>The line of a module.</summary>
    public const double ModuleHeight = 5.5;

    /// <summary>The height there is for persons and modules on a page.</summary>
    public const double ListHeight = PageHeight - 2 * Margin - TitleHeight - ColumnHeadingHeight - FooterHeight;

    /// <summary>The pages of <paramref name="persons"/>, in their order.</summary>
    public static IReadOnlyList<PersonReportPage> Pages(IReadOnlyList<PersonModules> persons)
    {
        ArgumentNullException.ThrowIfNull(persons);
        var pages = new List<PersonReportPage>();
        var page = new List<PersonModules>();
        var used = 0.0;
        foreach (var person in persons)
        {
            var height = HeightOf(person);
            if (page.Count > 0 && used + height > ListHeight) Finish();
            page.Add(person);
            used += height;
        }
        if (page.Count > 0) Finish();
        return pages;

        void Finish()
        {
            pages.Add(new([.. page], Math.Min(1, ListHeight / used)));
            page.Clear();
            used = 0;
        }
    }

    /// <summary>How high a person with their modules is when it isn't written smaller.</summary>
    public static double HeightOf(PersonModules person)
    {
        ArgumentNullException.ThrowIfNull(person);
        return PersonHeight + person.Modules.Count * ModuleHeight;
    }
}
