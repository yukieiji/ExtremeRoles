using Xunit;

using ExtremeRoles.Helper;

namespace ExtremeRoles.UnitTest.Helper;

public sealed class LoggingTests
{
    [Fact]
    public void SanitizeLogContent_ReplacesAmongUsPathWithMixedSeparatorsAndCase()
    {
        string log = @"Loading from c:\Program Files (x86)\Steam\steamapps\common\Among Us\BepInEx/plugins/ExtremeRoles.dll";
        string amongUsDir = @"C:\Program Files (x86)\Steam\steamapps\common\Among Us";

        string result = Logging.SanitizeLogContent(log, "", amongUsDir, null, null);

        Assert.Equal(@"Loading from <AmongUs>\BepInEx/plugins/ExtremeRoles.dll", result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesPersistentDataPathBeforeUserProfile()
    {
        string log = @"Save: C:\Users\TestUser\AppData\LocalLow\Innersloth\Among Us\config.json";
        string persistentDataPath = @"C:/Users/TestUser/AppData/LocalLow/Innersloth/Among Us";
        string userProfilePath = @"C:\Users\TestUser";

        string result = Logging.SanitizeLogContent(log, "", null, persistentDataPath, userProfilePath);

        Assert.Equal(@"Save: <PersistentDataPath>\config.json", result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesUserProfileAndOtherUsersPaths()
    {
        string log = @"A: C:\Users\MyUser\Desktop\file.txt B: D:/Users/OtherUser/Documents/log.txt";
        string userProfilePath = @"C:\Users\MyUser";

        string result = Logging.SanitizeLogContent(log, "", null, null, userProfilePath);

        Assert.Equal(@"A: <UserProfile>\Desktop\file.txt B: D:/Users/<User>/Documents/log.txt", result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesIpv4WhenConfigIpStartsWithHttp()
    {
        string log = "Connected to 192.168.10.25:22023";

        string result = Logging.SanitizeLogContent(log, "http://example.com", null, null, null);

        Assert.Equal("Connected to ***.***.***.***:22023", result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesExactConfigIp()
    {
        string log = "Connected to custom.server.local:22023";

        string result = Logging.SanitizeLogContent(log, "custom.server.local", null, null, null);

        Assert.Equal("Connected to ***.***.***.***:22023", result);
    }

    [Fact]
    public void SanitizeLogContent_IgnoresNullOrEmptyOrSeparatorOnlyInputs()
    {
        string log = "Plain log message without paths";

        string result = Logging.SanitizeLogContent(log, "", null, "", "\\\\/");

        Assert.Equal(log, result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesUncPathWithMixedSeparators()
    {
        string log = @"Read \\server\share\logs/output.txt";

        string result = Logging.SanitizeLogContent(log, "", @"\\server\share", null, null);

        Assert.Equal(@"Read <AmongUs>\logs/output.txt", result);
    }

    [Fact]
    public void SanitizeLogContent_ReplacesRootedUnixPath()
    {
        string log = "Read /opt/amongus/BepInEx/LogOutput.log";

        string result = Logging.SanitizeLogContent(log, "", "/opt/amongus", null, null);

        Assert.Equal("Read <AmongUs>/BepInEx/LogOutput.log", result);
    }
}
