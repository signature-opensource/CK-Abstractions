# Core types

This set of interfaces and attributes are in CK.Core namespace and appears in code base.
The Setup set of attributes applies to assemblies (in the conventional `AssemblyInfo.cs` file).

## CKTypeDefinerAttribute
Attribute that marks a type as being a "Definer" of a `IRealObject`, `IPoco` or `IAutoService`.
This defines the decorated object as a "base type" of the CK type: it is not itself a `IAutoService`, `IPoco` or `IRealObject` type but
its specializations are (unless they also are decorated with this attribute).
This is a little bit like an 'abstract' type regarding Auto Services, Poco or Real Objects.

## CKTypeSuperDefinerAttribute
Attribute that marks a type as being a "Definer of Definer". When `CKTypeDefinerAttribute` is the "father"
of the actual CK type, this one acts as a "grand father".

## ExcludedCKTypeAttribute
This attribute excludes the decorated type from Automatic DI discovery process. It doesn't cancel the
nature of the type (a public interface that is a ISingletonAutoService is what it is and any class that
implements it will be an auto service): this attribute should be used on classes and to have an effect
it must decorate a Type and all its specializations: exclusion doesn't propagate to specializations.

If this attribute can decorate an interface, it is to open a door to a future "strong", "propagatable",
"inheritable" exclusion and to handle an edge case: an excluded generic interface
definition propagates its exclusion to its closed generic types (that is also an interface).

Exclusion is rather exceptional and used in advanced scenario: types are excluded explicitly, bottom up
in the hierarchy.

## ExternalNameAttribute
[[ExternalName](ExternalNameAttribute.cs)] gives an interface, a class or an enum its name (and its previous names)
outside of .NET, instead of its C# name with its namespace: the Poco type system uses it for the names of the IPoco
(on their primary interface only), the records and the enums.

## Mappings: ISingleMappingAttribute, IMultipleMappingAttribute and INotMappedAttribute
These [Mapping](Mapping) contracts describe how abstractions (interfaces and abstract classes) are mapped to their
implementations, for any engine that handles mappings:

- An [`ISingleMappingAttribute`](Mapping/ISingleMappingAttribute.cs) makes the decorated abstraction a single one:
  at most one implementation is mapped to it. [`[IsSingle]`](Mapping/IsSingleAttribute.cs) implements it (it has no
  effect on the Automatic DI engine).
- An [`IMultipleMappingAttribute`](Mapping/IMultipleMappingAttribute.cs) makes it a multiple one: all its
  implementations are mapped to it. [`[IsMultiple]`](AutoDI/IsMultipleAttribute.cs) implements it.
- An [`INotMappedAttribute`](Mapping/INotMappedAttribute.cs) revokes the mappings of the decorated type only:
  it is not an abstraction to map to, and not an implementation mapped to its abstractions.

The cardinality is inherited by the specializations: a single abstraction can specialize a multiple one, the reverse
is an error. The revocation is never inherited: the specializations of a not mapped type are mapped.

The mapping is automatic, the membership is not: an engine maps the implementations it selects, it never selects a
type because it implements an abstraction.

## AlsoRegisterTypeAttribute&lt;T&gt;
[[AlsoRegisterType&lt;T&gt;](AlsoRegisterTypeAttributes.cs)] enables any selected type to indicate that one or
more other types must also be considered. It exists with 1 to 8 generic parameters
(`[AlsoRegisterType<T1, T2, ..., T8>]`), can decorate a class, an interface, a struct or an enum and can
be applied multiple times. An excluded target is an error.

**A Poco compliant target is a Poco type:** CK.Poco.Engine registers it in the Poco type system of the App (an enum, a
record, a collection, a basic type...), so `[AlsoRegisterType<UserMessageLevel>]` makes the enum a Poco type even when
no `IPoco` uses it. The other targets (services, real objects) are not concerned.

**`AlsoRegisterTypeAttribute<T>` can be specialized:** a specialization is an `[AlsoRegisterType]` whose target is its
`T` (the type cache recognizes it by its base class). CK.TypeScript's `[RegisterTypeScriptType<T>]` is one: it adds the
TypeScript settings of the type (its folder, its file name...).

**On an attribute class, it brings its types wherever the attribute is used:** on a type, or on one of its members
(a method, a property, a field, an event), declared or inherited (from its base classes and its interfaces). A type that
carries such an attribute, or whose member does, considers the attribute's types as its own `[AlsoRegisterType]`. Cris
uses it: `[CommandHandler]` brings the `CrisDirectory`, so an App that has a handler always has the directory.

[[OptionalAlsoRegisterType&lt;T&gt;](OptionalAlsoRegisterTypeAttributes.cs)] is its optional form: "if I'm in, this
type must also be in, but if it's not here I can live with that". It has the same forms; an excluded target is simply
not added, and the target keeps its own optionality (an optional package stays optional until something requires it).
A Poco compliant target that is added is registered like a required one.

## ISpaceKindAttribute
[ISpaceKindAttribute](ISpaceKindAttribute.cs) is the base of the space kinds: an interface that extends it, implemented by
attribute classes, names a space; a type is in the space when one of its attributes implements it. A client feature
declares the space of the types that interest it (`[PartyClientFeature( "TypeScript", Space = typeof( ITypeScriptSpaceKindAttribute ) )]`):
the TypeScript packages and groups are in the TypeScript space because their attributes implement
`ITypeScriptSpaceKindAttribute`. A space kind can extend another one (`INgAppSpaceKindAttribute` extends the TypeScript
one): a type in several spaces needs all their features. A space is independent of the ResourceSpace: any type can be in
one.

A type of a space that strongly includes a type of another space (`[Requires]`, `[Children]`, `[Package]`,
`[AlsoRegisterType]`) must be in that space too: a TypeScript package that requires an Angular package is an Angular
package. The types in no space are free.
