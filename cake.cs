#!
#:sdk Cake.Sdk
#:property TargetFramework=net11.0
#:package NewBitLabs.Cake
#:package Google.Apis.AndroidPublisher.v3

using Google.Apis.AndroidPublisher.v3;
using Google.Apis.AndroidPublisher.v3.Data;
using Google.Apis.Auth.OAuth2;

var rootProject = "cake.proj";
var testProject = "test/dirs.proj";
var docsProject = "docs/dirs.proj";
var buildSettings = new DotNetMSBuildSettings().SetConfiguration("Release");
var preRelease = ApplyPreReleaseArgument(buildSettings);

var target = Argument<string>("target");

Information("Version: v{0}", GetInformationalVersion());

if (VNext(target, autoIncrement: Argument("increment", "minor"))) return;

var renovate = AddRenovateTask();

var restore = Task("Restore")
    .Does(() => DotNetRestore(rootProject, new()
    {
        MSBuildSettings = buildSettings
    }));

var build = Task("Build")
    .IsDependentOn(restore)
    .Does(() => DotNetBuild(rootProject, new()
    {
        MSBuildSettings = buildSettings,
        NoRestore = true,
    }));

var test = Task("Test")
    .IsDependentOn(build)
    .Does(() => DotNetBuild(testProject, new()
    {
        MSBuildSettings = buildSettings,
        NoRestore = true,
        ArgumentCustomization = args => args.Append("-t:Test"),
    }));

var docs = Task("Docs")
    .Does(() => DotNetBuild(docsProject, new()
    {
        MSBuildSettings = buildSettings,
    }))
    .Does(() =>
    {
        var settings = new DotNetRunSettings
        {
            Configuration = "Release",
            NoBuild = true,
            NoRestore = true,
        };
        var args = new ProcessArgumentBuilder()
            .Append("build")
            .Append("--base-url")
            .Append(Argument("docs-base-url", EnvironmentVariable("DOCS_BASE_URL") ?? "/"))
            .Append("--output")
            .AppendQuoted(MakeAbsolute(Directory("artifacts/pages")).FullPath);

        DotNetRun("docs/GPT.Docs/GPT.Docs.csproj", args, settings);
    });

var pullRequest = Task("Pull-Request")
    .IsDependentOn(build)
    .IsDependentOn(test)
    .IsDependentOn(docs);

var checkVersion = Task("Check-Version")
    .Does(() =>
    {
        var version = MinVer(defaultPreReleaseIdentifiers: preRelease ?? "dev");
        var tag = GetBuildRepository().Tag;
        if (tag is not null && tag != $"v{version}")
            throw new CakeException($"Tag {tag} builds version {version}");
        if (tag is null && !version.Contains('-'))
            throw new CakeException($"Version {version} is a release: publish it from its tag's run");
        Information("Version: {0}", version);
    });

var publishAndroid = Task("Publish-Android")
    .IsDependentOn(build)
    .Does(() => CleanDirectory("publish/android"))
    .Does(() =>
    {
        var settings = buildSettings.WithProperty("AndroidPackageFormat", "aab");
        string? file = null;
        if (!HasArgument("debug"))
        {
            var keystore = EnvironmentVariable("ANDROID_KEYSTORE")
                ?? throw new CakeException("Environment variable `ANDROID_KEYSTORE` was not provided; `--debug` signs with the debug key");
            var alias = EnvironmentVariable("ANDROID_KEY_ALIAS")
                ?? throw new CakeException("Environment variable `ANDROID_KEY_ALIAS` was not provided");
            file = MakeAbsolute(File("artifacts/android/upload.keystore")).FullPath;
            EnsureDirectoryExists("artifacts/android");
            System.IO.File.WriteAllBytes(file, Convert.FromBase64String(keystore));

            // env: makes MSBuild read the passwords itself, so they never reach the command line or the log
            settings
                .WithProperty("AndroidKeyStore", "true")
                .WithProperty("AndroidSigningKeyStore", file)
                .WithProperty("AndroidSigningKeyAlias", alias)
                .WithProperty("AndroidSigningStorePass", "env:ANDROID_KEYSTORE_PASSWORD")
                .WithProperty("AndroidSigningKeyPass", "env:ANDROID_KEY_PASSWORD");
        }
        try
        {
            DotNetPublish("src/GPT.UI.Android/GPT.UI.Android.csproj", new()
            {
                MSBuildSettings = settings,
                NoRestore = true,
                OutputDirectory = "publish/android",
            });
        }
        finally
        {
            if (file is not null) System.IO.File.Delete(file);
        }
    });

var playPush = Task("Play-Push")
    .IsDependentOn(checkVersion)
    .IsDependentOn(build)
    .IsDependentOn(test)
    .IsDependentOn(publishAndroid)
    .WithCriteria(() => !string.IsNullOrEmpty(EnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS")), "Environment variable `GOOGLE_APPLICATION_CREDENTIALS` was not provided")
    .Does(async () =>
    {
        var applicationId = "com.panoukos41.apps.gpt";
        var bundle = GetFiles("publish/android/*-Signed.aab").Single().FullPath;
        var track = Argument("play-track", EnvironmentVariable("PLAY_TRACK") ?? "internal");
        var status = Argument("play-status", EnvironmentVariable("PLAY_STATUS") ?? "completed");

        var credential = (await GoogleCredential.GetApplicationDefaultAsync()).CreateScoped(AndroidPublisherService.Scope.Androidpublisher);
        using var play = new AndroidPublisherService(new() { HttpClientInitializer = credential, ApplicationName = "GPT.Cake" });
        var edit = await play.Edits.Insert(new AppEdit(), applicationId).ExecuteAsync();

        await using var stream = System.IO.File.OpenRead(bundle);
        var upload = play.Edits.Bundles.Upload(applicationId, edit.Id, stream, "application/octet-stream");
        var progress = await upload.UploadAsync();
        if (progress.Exception is not null) throw new CakeException($"Upload of {bundle} failed", progress.Exception);
        var versionCode = upload.ResponseBody?.VersionCode ?? throw new CakeException("Google Play returned no versionCode");

        var release = new TrackRelease { VersionCodes = [versionCode], Status = status };
        await play.Edits.Tracks.Update(new Track { TrackValue = track, Releases = [release] }, applicationId, edit.Id, track).ExecuteAsync();
        await play.Edits.Commit(applicationId, edit.Id).ExecuteAsync();

        Information("Google Play: versionCode {0} on {1} ({2})", versionCode, track, status);
        if (GitHubActions.IsRunningOnGitHubActions)
        {
            GitHubActions.Commands.SetStepSummary($"""
                ### 📱 Google Play

                versionCode `{versionCode}` on `{track}` ({status})
                """);
        }
    });

RunTarget(target);
