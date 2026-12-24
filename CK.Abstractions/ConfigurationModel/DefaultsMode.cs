namespace CK.Core;

/// <summary>
/// How the <c>"Defaults"</c> of the ancestors of a section complete it: see <see cref="ConfigurationModelAttribute.Defaults"/>
/// (a model) and <see cref="ConfigurationDefaultsAttribute"/> (one property).
/// </summary>
public enum DefaultsMode
{
    /// <summary>
    /// A key that the section doesn't have is looked up in the <c>"Defaults"</c> above it, the nearest first. The default.
    /// </summary>
    MergeKeyByKey,

    /// <summary>
    /// The nearest level that has the section gives all of it: the farther levels don't complete it. For a section whose keys
    /// make sense together only (a set and its exclusions).
    /// </summary>
    Nearest,

    /// <summary>
    /// Read on the owner's own section only: a value in a <c>"Defaults"</c> above it is an error, not silently ignored. For an
    /// identity (a name, an address), a structure, or a setting that must be configured on each section (a security setting:
    /// its trust anchors, its keys...).
    /// </summary>
    None
}
