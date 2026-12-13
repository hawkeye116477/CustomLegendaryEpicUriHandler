using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CliWrap;
using CliWrap.Buffered;
using CustomLegendaryEpicUriHandler.Models;

namespace CustomLegendaryEpicUriHandler
{
    public class LegendarySettings
    {
        private static string HandlerConfigPath
        {
            get
            {
                var handlerDefaultConfigPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "CustomLegendaryEpicUriHandler");
                var configPath = handlerDefaultConfigPath;
                if (!Directory.Exists(configPath))
                {
                    configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "Playnite", "ExtensionsData", "ead65c3b-2f8f-4e37-b4e6-b3de6be540c6");
                }

                if (Directory.Exists(configPath))
                {
                    return configPath;
                }

                var envHandlerConfigPath = Environment.GetEnvironmentVariable("CustomLegendaryEpicUriHandler_CONFIG_PATH");
                var envDirCreated = false;
                if (!string.IsNullOrWhiteSpace(envHandlerConfigPath))
                {
                    try
                    {
                        Directory.CreateDirectory(envHandlerConfigPath);
                        envDirCreated = true;
                        configPath = envHandlerConfigPath;
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine(ex);
                    }
                }

                if (!envDirCreated)
                {
                    configPath = handlerDefaultConfigPath;
                }

                return configPath;
            }
        }

        private static string ClientExecPath
        {
            get
            {
                var path = LauncherPath;
                return string.IsNullOrEmpty(path) ? string.Empty : path;
            }
        }

        private static string ConfigPath
        {
            get
            {
                var defaultConfigPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "legendary");
                var configPath = "";
                var envLegendaryConfigPath = Environment.GetEnvironmentVariable("LEGENDARY_CONFIG_PATH");
                var savedSettings = HandlerSettings;
                if (savedSettings != null && savedSettings.LauncherConfigPath != "")
                {
                    var savedConfigPath = savedSettings.LauncherConfigPath;
                    if (Directory.Exists(savedConfigPath))
                    {
                        return savedConfigPath;
                    }
                }
                if (!string.IsNullOrWhiteSpace(envLegendaryConfigPath))
                {
                    try
                    {
                        Directory.CreateDirectory(envLegendaryConfigPath);
                        configPath = envLegendaryConfigPath;
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"Invalid path in LEGENDARY_CONFIG_PATH variable {envLegendaryConfigPath}: {ex}");
                    }
                }
                if (string.IsNullOrWhiteSpace(configPath))
                {
                    var configPaths = new List<string>
                    {
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "heroic", "legendaryConfig", "legendary"),
                        defaultConfigPath
                    };
                    if (!string.IsNullOrWhiteSpace(LauncherPath))
                    {
                        configPaths.Add(Path.Combine(Path.GetDirectoryName(LauncherPath)!, "legendaryConfig"));
                    }
                    var loginConfigPath = "";
                    DateTime installedlastWrite = DateTime.MinValue;
                    DateTime loginLastWrite = DateTime.MinValue;

                    foreach (var singleConfigPath in configPaths)
                    {
                        var installedFile = Path.Combine(singleConfigPath, "installed.json");
                        var loginFile = Path.Combine(singleConfigPath, "current_user.json");
                        var secondLoginFile = Path.Combine(singleConfigPath, "user.json");

                        var installedFileInfo = new FileInfo(installedFile);
                        if (installedFileInfo.Exists && installedFileInfo.LastWriteTime > installedlastWrite && installedFileInfo.Length > 2)
                        {
                            installedlastWrite = installedFileInfo.LastWriteTime;
                            configPath = singleConfigPath;
                        }
                        else
                        {
                            var loginFileInfo = new FileInfo(loginFile);
                            var secondLoginFileInfo = new FileInfo(secondLoginFile);
                            if (loginFileInfo.Exists && loginFileInfo.LastWriteTime > loginLastWrite && loginFileInfo.Length > 2)
                            {
                                loginLastWrite = loginFileInfo.LastWriteTime;
                                loginConfigPath = singleConfigPath;
                            }
                            if (secondLoginFileInfo.Exists && secondLoginFileInfo.LastWriteTime > loginLastWrite && secondLoginFileInfo.Length > 2)
                            {
                                loginLastWrite = secondLoginFileInfo.LastWriteTime;
                                loginConfigPath = singleConfigPath;
                            }
                        }
                    }
                    if (string.IsNullOrWhiteSpace(configPath))
                    {
                        configPath = loginConfigPath;
                    }
                    if (string.IsNullOrWhiteSpace(configPath))
                    {
                        configPath = defaultConfigPath;
                    }
                }
                return configPath;
            }
        }

        public static Dictionary<string, string> DefaultEnvironmentVariables
        {
            get
            {
                var envDict = new Dictionary<string, string>();
                var heroicLegendaryConfigPath =
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "heroic",
                        "legendaryConfig", "legendary");
                if (ConfigPath == heroicLegendaryConfigPath)
                {
                    envDict.Add("LEGENDARY_CONFIG_PATH", ConfigPath);
                }

                return envDict;
            }
        }

        private static HandlerSettingsModel HandlerSettings
        {
            get
            {
                var settingsPath = Path.Combine(HandlerConfigPath, "config.json");
                var legendaryPluginSettings = new HandlerSettingsModel();
                if (!File.Exists(settingsPath))
                {
                    return legendaryPluginSettings;
                }

                var content = File.ReadAllText(settingsPath);
                if (string.IsNullOrEmpty(content) ||
                    !Serialization.TryFromJson<HandlerSettingsModel>(content, out var newHandlerSettings))
                {
                    return legendaryPluginSettings;
                }

                if (newHandlerSettings != null)
                {
                    legendaryPluginSettings = newHandlerSettings;
                }

                return legendaryPluginSettings;
            }
        }

        private static string HeroicLegendaryPath
        {
            get
            {
                var heroicPath = Path.GetDirectoryName(UninstallProgramList.GetUnistallProgramsList()
                                                                           .FirstOrDefault(p => p.DisplayName?.StartsWith("Heroic") == true
                                                                                && p.Publisher == "Heroic Games Launcher")
                                                                          ?.DisplayIcon?.Split(',')[0]);
                if (string.IsNullOrEmpty(heroicPath))
                {
                    heroicPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        @"Programs\heroic");
                }

                var heroicResourcesBasePath = Path.Combine(@$"{heroicPath}\resources\app.asar.unpacked\build\bin");
                var path = Path.Combine(heroicResourcesBasePath, @"win32\");
                if (!Directory.Exists(path))
                {
                    path = Path.Combine(heroicResourcesBasePath, @"x64\win32\");
                }

                return path;
            }
        }

        public static string LauncherPath
        {
            get
            {
                string[] validLegendaryBinaries = ["legendary_windows_x86_64.exe", "legendary_windows_x64.exe", "legendary.exe"];
                var launcherPath = "";
                string? envPath = Environment.GetEnvironmentVariable("PATH")
                                           ?
                                          .Split([Path.PathSeparator], StringSplitOptions.RemoveEmptyEntries)
                                             .Where(p => p.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                                             .SelectMany(pathEntry => validLegendaryBinaries.Select(legendaryBinary =>
                                                  Path.Combine(pathEntry.Trim(), legendaryBinary)))
                                             .FirstOrDefault(File.Exists);
                if (!string.IsNullOrWhiteSpace(envPath))
                {
                    launcherPath = envPath;
                }
                else
                {
                    var launcherMatches = validLegendaryBinaries
                                         .Select(legendaryBinary => Path.Combine(HeroicLegendaryPath, legendaryBinary))
                                         .Where(File.Exists)
                                         .ToList();
                    if (launcherMatches.Count == 0)
                    {
                        var pf64 = Environment.GetEnvironmentVariable("ProgramW6432");
                        if (string.IsNullOrEmpty(pf64))
                        {
                            pf64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                        }

                        var launcherBasePath = Path.Combine(pf64, "Legendary");
                        launcherMatches = validLegendaryBinaries.Select(legendaryBinary => Path.Combine(launcherBasePath, legendaryBinary))
                                                                .Where(File.Exists)
                                                                .ToList();
                    }

                    if (launcherMatches.Count > 0)
                    {
                        launcherPath = launcherMatches.First();
                    }
                }

                var savedSettings = HandlerSettings;
                if (savedSettings.SelectedFullLauncherPath != "" &&
                    File.Exists(savedSettings.SelectedFullLauncherPath))
                {
                    launcherPath = savedSettings.SelectedFullLauncherPath;
                }

                if (string.IsNullOrEmpty(launcherPath) || !File.Exists(launcherPath))
                {
                    launcherPath = "";
                }

                return launcherPath;
            }
        }

        public static async Task<LegendaryGameInfo.Rootobject?> GetGameInfo(LegendaryGameInfo.Game installData)
        {
            var gameID = installData.App_name;
            var manifest = new LegendaryGameInfo.Rootobject();
            var cacheInfoPath = Path.Combine(HandlerConfigPath, "infocache");
            var cacheInfoFile = Path.Combine(cacheInfoPath, gameID + ".json");
            if (!Directory.Exists(cacheInfoPath))
            {
                Directory.CreateDirectory(cacheInfoPath);
            }

            var correctJson = false;
            if (File.Exists(cacheInfoFile))
            {
                var content = await File.ReadAllTextAsync(cacheInfoFile);
                if (!string.IsNullOrWhiteSpace(content))
                {
                    if (Serialization.TryFromJson<LegendaryGameInfo.Rootobject>(content, out var newManifest))
                    {
                        if (newManifest is { Game: not null })
                        {
                            manifest = newManifest;
                            correctJson = true;
                        }
                    }
                }
            }

            if (gameID == null)
            {
                return null;
            }

            if (correctJson)
            {
                return manifest;
            }

            var result = await Cli.Wrap(ClientExecPath)
                                  .WithArguments(["info", gameID, "--json"])
                                  .WithEnvironmentVariables(DefaultEnvironmentVariables!)
                                  .AddCommandToLog()
                                  .WithValidation(CommandResultValidation.None)
                                  .ExecuteBufferedAsync();
            if (result.ExitCode != 0)
            {
                await Console.Error.WriteLineAsync("[Legendary]" + result.StandardError);
                manifest.ErrorDisplayed = true;
            }
            else
            {
                await File.WriteAllTextAsync(cacheInfoFile, result.StandardOutput);
                if (Serialization.TryFromJson<LegendaryGameInfo.Rootobject>(result.StandardOutput, out var newManifest))
                {
                    manifest = newManifest;
                }
            }

            return manifest;
        }
    }
}