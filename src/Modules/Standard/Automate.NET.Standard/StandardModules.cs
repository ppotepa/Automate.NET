using Automate.NET.Core;
using Automate.NET.Standard.Collections;
using Automate.NET.Standard.DateTime;
using Automate.NET.Standard.Files;
using Automate.NET.Standard.Http;
using Automate.NET.Standard.Json;
using Automate.NET.Standard.OS;
using Automate.NET.Standard.Process;
using Automate.NET.Standard.Text;

namespace Automate.NET.Standard;

public static class StandardModules
{
    public static IReadOnlyList<ILanguageModule> Create() => new ILanguageModule[]
    {
        new TextModule(),
        new FilesModule(),
        new DateTimeModule(),
        new OSModule(),
        new ProcessModule(),
        new JsonModule(),
        new HttpModule(),
        new CollectionsModule()
    };
}
