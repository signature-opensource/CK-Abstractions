namespace CK.Core;

/// <summary>
/// The base of the space kinds. A space kind is an interface that extends this one and that attribute classes implement:
/// a type is in the space when one of its attributes implements it. A space groups the types that a feature is about
/// (CK.TypeScript's <c>ITypeScriptSpaceKindAttribute</c>: the TypeScript packages and groups); it is independent of what
/// the types are (a resource group or any other type).
/// <para>
/// A client feature declares its space (CK.AppIdentity.PartyClient's <c>PartyClientFeatureAttribute.Space</c>): the types
/// of the space are of interest to a client that has the feature. A space kind can extend another one (an Angular type
/// is a TypeScript type): a type in several spaces needs the features of all of them.
/// </para>
/// <para>
/// A space kind is a pure marker: it extends only this interface or other space kinds. An interface that extends another
/// one too (CK.TypeScript's <c>ITypeScriptGroupOrPackageAttribute</c>, an <c>IEngineAttribute</c> that extends the
/// TypeScript space kind) is not a space kind: the attributes that implement it are in the spaces that it extends.
/// </para>
/// <para>
/// A space kind is carried by attributes only, never implemented by a type: the attributes of the engine are not
/// inherited, each type states its own spaces.
/// </para>
/// </summary>
public interface ISpaceKindAttribute
{
}
