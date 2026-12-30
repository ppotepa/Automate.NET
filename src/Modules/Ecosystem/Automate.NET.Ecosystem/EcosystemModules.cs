using Automate.NET.Archive;
using Automate.NET.Cache;
using Automate.NET.Cache.Redis;
using Automate.NET.Cloud;
using Automate.NET.Core;
using Automate.NET.Crypto;
using Automate.NET.Csv;
using Automate.NET.Email;
using Automate.NET.Email.Graph;
using Automate.NET.Email.SendGrid;
using Automate.NET.Email.Smtp;
using Automate.NET.Identity;
using Automate.NET.Network;
using Automate.NET.Secrets;
using Automate.NET.Secrets.Aws;
using Automate.NET.Secrets.Azure;
using Automate.NET.Sql;
using Automate.NET.Sql.PostgreSql;
using Automate.NET.Sql.Sqlite;
using Automate.NET.Sql.SqlServer;
using Automate.NET.Standard;
using Automate.NET.Storage;
using Automate.NET.Storage.Azure;
using Automate.NET.Storage.FileSystem;
using Automate.NET.Storage.S3;
using Automate.NET.Web;
using Automate.NET.Xml;
using SystemModule = Automate.NET.System.SystemModule;

namespace Automate.NET.Ecosystem;

public static class EcosystemModules
{
    public static IReadOnlyList<ILanguageModule> Core() => StandardModules.Create();
    public static IReadOnlyList<ILanguageModule> Data() => Distinct(Core().Concat(new ILanguageModule[] { new CsvModule(), new XmlModule(), new SqlModule() }));
    public static IReadOnlyList<ILanguageModule> Infrastructure() => Distinct(Core().Concat(new ILanguageModule[] { new StorageModule(), new CacheModule(), new ArchiveModule(), new CryptoModule(), new EmailModule(), new NetworkModule(), new WebModule(), new SecretsModule(), new IdentityModule(), new Automate.NET.Random.RandomModule(), new SystemModule(), new CloudModule() }));
    public static IReadOnlyList<ILanguageModule> Providers() => Distinct(Infrastructure().Concat(Data()).Concat(new ILanguageModule[] { new FileSystemStorageModule(), new AzureBlobStorageModule(), new S3StorageModule(), new RedisCacheModule(), new SmtpEmailModule(), new SendGridEmailModule(), new GraphEmailModule(), new AzureSecretsModule(), new AwsSecretsModule(), new SqlServerModule(), new PostgreSqlModule(), new SqliteModule() }));
    public static IReadOnlyList<ILanguageModule> All() => Providers();
    private static IReadOnlyList<ILanguageModule> Distinct(IEnumerable<ILanguageModule> modules) => modules.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToArray();
}
