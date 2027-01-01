using System;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using TrapShack.Shell.Core.Plugin;

namespace TrapShack.Shell.Test;

[TestFixture]
public class PluginSettingConfigurationTest
{
    [Test]
    public void ReadsTheSettingsTemplateOfAPlugin()
    {
        var model = JsonRPCPluginBase.ParseSettingConfiguration("""
            $schema: https://example.com/schema.json
            body:
              - type: textBlock
                attributes:
                  description: Enter your key
              - type: passwordBox
                attributes:
                  name: key
                  label: "Key:"
                  passwordChar: "*"
                  validation: true
              - type: dropdown
                attributes:
                  name: size
                  defaultValue: small
                  options:
                    - small
                    - large
              - type: hyperlink
                attributes:
                  urlLabel: Help
                  url: https://example.com/help
            """);

        ClassicAssert.AreEqual("https://example.com/schema.json", model.Schema);
        ClassicAssert.AreEqual(4, model.Body.Count);
        ClassicAssert.AreEqual("Enter your key", model.Body[0].Attributes.Description);
        ClassicAssert.AreEqual('*', model.Body[1].Attributes.passwordChar);
        ClassicAssert.IsTrue(model.Body[1].Attributes.Validation);
        ClassicAssert.AreEqual(new[] { "small", "large" }, model.Body[2].Attributes.Options);
        ClassicAssert.AreEqual("small", model.Body[2].Attributes.DefaultValue);
        ClassicAssert.AreEqual(new Uri("https://example.com/help"), model.Body[3].Attributes.url);
    }
}
