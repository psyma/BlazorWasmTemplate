using System.Globalization;

namespace BlazorWasmTemplate.Client.Locales;

[global::System.CodeDom.Compiler.GeneratedCodeAttribute("System.Resources.Tools.StronglyTypedResourceBuilder", "17.0.0.0")]
[global::System.Diagnostics.DebuggerNonUserCodeAttribute()]
[global::System.Runtime.CompilerServices.CompilerGeneratedAttribute()]
public class Resources
{
    private static global::System.Resources.ResourceManager? _resourceMan;
    private static global::System.Globalization.CultureInfo? _resourceCulture;
    [global::System.Diagnostics.CodeAnalysis.SuppressMessageAttribute("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    internal Resources()
    {
    }

    /// <summary>
    ///   Returns the cached ResourceManager instance used by this class.
    /// </summary>
    [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState
        .Advanced)]
    public static global::System.Resources.ResourceManager ResourceManager
    {
        get
        {
            if (object.ReferenceEquals(_resourceMan, null))
            {
                global::System.Resources.ResourceManager temp =
                    new global::System.Resources.ResourceManager(
                        "BlazorWasmTemplate.Client.Locales.Resources", typeof(Resources).Assembly);
                _resourceMan = temp;
            }

            return _resourceMan;
        }
    }

    /// <summary>
    ///   Overrides the current thread's CurrentUICulture property for all
    ///   resource lookups using this strongly typed resource class.
    /// </summary>
    [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Advanced)]
    public static CultureInfo? Culture
    {
        get { return _resourceCulture; }
        set { _resourceCulture = value; }
    }
}