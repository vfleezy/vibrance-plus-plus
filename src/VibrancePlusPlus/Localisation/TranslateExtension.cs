using System;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace VibrancePlusPlus.Localisation;

[MarkupExtensionReturnType(typeof(string))]
public sealed class TranslateExtension : MarkupExtension
{
    [ConstructorArgument("key")]
    public string Key { get; set; } = string.Empty;

    public TranslateExtension()
    {
    }

    public TranslateExtension(string key) => Key = key;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding
        {
            Mode = BindingMode.OneWay,
            Source = StringLibrary.Current,
            Path = new PropertyPath("[" + Key + "]"),
        };

        return binding.ProvideValue(serviceProvider);
    }
}
