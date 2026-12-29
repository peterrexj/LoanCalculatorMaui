namespace LoanCalculatorMaui.Extensions;

/// <summary>
/// Third-party software and fonts shipped in the app, and the notices their licences require us to keep.
/// Shown by <see cref="View.LicencesPage"/> (Settings > Open source licences). Keep in step with the
/// PackageReference list in LoanCalculatorMaui.csproj and the files in Resources/Fonts.
/// </summary>
public static class OpenSourceNotices
{
    public sealed record Notice(string Name, string Licence, string Copyright, string Url);

    public const string Intro =
        "Loan Affordability Calculator is built with the open source software and fonts below. " +
        "Each is used under the licence shown. Thank you to their authors.";

    public static readonly Notice[] All =
    {
        new(".NET MAUI and .NET libraries", "MIT", "Copyright (c) .NET Foundation and Contributors / Microsoft Corporation", "https://github.com/dotnet/maui"),
        new(".NET Community Toolkit for MAUI", "MIT", "Copyright (c) .NET Foundation and Contributors", "https://github.com/CommunityToolkit/Maui"),
        new("SkiaSharp", "MIT", "Copyright (c) Microsoft Corporation and Contributors; Skia: Copyright (c) Google Inc.", "https://github.com/mono/SkiaSharp"),
        new("Sentry SDK for .NET (crash reports)", "MIT", "Copyright (c) Sentry Team and Contributors", "https://github.com/getsentry/sentry-dotnet"),
        new("Plugin.InAppBilling", "MIT", "Copyright (c) James Montemagno", "https://github.com/jamesmontemagno/InAppBillingPlugin"),
        new("Syncfusion Essential Studio for .NET MAUI", "Syncfusion Community License (commercial software)", "Copyright (c) Syncfusion, Inc.", "https://www.syncfusion.com"),
        new("Lato", "SIL Open Font License 1.1", "Copyright (c) Lukasz Dziedzic", "https://www.latofonts.com"),
        new("Nunito", "SIL Open Font License 1.1", "Copyright (c) The Nunito Project Authors", "https://github.com/googlefonts/nunito"),
        new("Quicksand", "SIL Open Font License 1.1", "Copyright (c) The Quicksand Project Authors", "https://github.com/andrew-paglinawan/QuicksandFamily"),
        new("Raleway", "SIL Open Font License 1.1", "Copyright (c) The Raleway Project Authors", "https://github.com/impallari/Raleway"),
        new("Merriweather", "SIL Open Font License 1.1", "Copyright (c) The Merriweather Project Authors", "https://github.com/EbenSorkin/Merriweather"),
        new("Source Serif 4", "SIL Open Font License 1.1", "Copyright (c) Adobe Systems Incorporated", "https://github.com/adobe-fonts/source-serif"),
        new("Playfair Display", "SIL Open Font License 1.1", "Copyright (c) The Playfair Display Project Authors", "https://github.com/clauseggers/Playfair"),
        new("Pacifico", "SIL Open Font License 1.1", "Copyright (c) The Pacifico Project Authors", "https://github.com/googlefonts/Pacifico"),
        new("Noto Sans (used in PDF reports)", "SIL Open Font License 1.1", "Copyright (c) The Noto Project Authors", "https://github.com/notofonts/latin-greek-cyrillic"),
        new("Open Sans (used in PDF reports)", "Apache License 2.0 or SIL Open Font License 1.1, depending on the font version", "Copyright (c) The Open Sans Project Authors", "https://github.com/googlefonts/opensans"),
    };

    public const string MitText =
        "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and " +
        "associated documentation files (the \"Software\"), to deal in the Software without restriction, " +
        "including without limitation the rights to use, copy, modify, merge, publish, distribute, " +
        "sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is " +
        "furnished to do so, subject to the following conditions:\n\n" +
        "The above copyright notice and this permission notice shall be included in all copies or " +
        "substantial portions of the Software.\n\n" +
        "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING " +
        "BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND " +
        "NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, " +
        "DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, " +
        "OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.";

    public const string OflSummary =
        "These fonts are licensed under the SIL Open Font License, Version 1.1. They are bundled with this " +
        "app unmodified and are not sold on their own. The licence permits use, study, copying and " +
        "redistribution with attribution, and the fonts may not be sold by themselves. The full licence " +
        "text is at https://openfontlicense.org";

    public const string ApacheSummary =
        "Licensed under the Apache License, Version 2.0. You may obtain a copy of the licence at " +
        "https://www.apache.org/licenses/LICENSE-2.0. Software distributed under the licence is " +
        "distributed on an \"AS IS\" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND.";
}
