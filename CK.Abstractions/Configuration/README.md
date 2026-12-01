# The configuration

The declarations of the CKomposable configuration: what a package declares so that it can be configured (a configurable
type, its options, an App singleton, a configurable real object), the model of its configuration and the attributes that describe it, and what the
generated code of an App gives its host (the values and locks burnt by the build). Like the rest of CK.Abstractions,
they hold almost no logic: the App builder, the engines and the tools (the configurator) give them their meaning.

The models are in [ConfigurationModel](../ConfigurationModel), the rest in this folder. Everything is in the `CK.Core`
namespace.

## The singletons

An App configures its **singletons**: a type that carries
[`[ConfigurationSection( "Name" )]`](ConfigurationSectionAttribute.cs) is configured by the
`"Singletons": { "Name": … }` of the App, at the same path in its host's configuration (its run time code reads
`"Singletons:Name"`). A singleton has no activation and no options: it applies in every App whose type set holds it,
with its defaults without a section. Its engine side, if any, is the implementation of an engine attribute that it
carries: its actions read its configuration (the Compile view of its model) from the engine run.

## The configurable real objects

An AppContext configures its **configurable real objects**: a real object (`IRealObject`) that is its own configuration
model (`IConfigurationModel`) and carries [`[ConfigurableRealObject( "Name" )]`](ConfigurableRealObjectAttribute.cs). It
models the external world that the Apps of the AppContext share (a database server): it is configured by the
`"RealObjects": { "Name": … }` at the root of the "ckonf.json" of the AppContext, and its run time code reads the same path
(`"RealObjects:Name"`) in the configuration of each host whose App contains it.

```csharp
[ConfigurableRealObject( "SqlServer" )]
public class SqlServerConfiguration : IRealObject, IConfigurationModel { ... }
```

- **No activation:** it applies when its type is in the type set of an App, with its defaults without a section;
  `"Name": false` is an error. Its defaults are its property initializers.
- **Specialization:** the attribute is inherited, the name comes from the base that declares it (declaring it again on a
  specialization is an error). Its model is its most specialized type in a type set: the only leaf class derived from the
  decorated one (two leaves are an error; the class must be concrete). The section is validated with the most
  specialized type of the whole AppContext (the leaves of its Apps are on one chain of specializations), each host receives
  the keys of its own type only.
- The engine side, if any, is the implementation of an engine attribute that it carries: its actions read its
  configuration from the engine run (the Compile view, or the whole model with the values of the build for an action on
  the external world at build time). At run time, the generated code sets its properties from the host's configuration
  before any real object configures its services.

`[ConfigurationSection]` and `[ConfigurableRealObject]` both name a section: they implement
[`IConfigurationSectionAttribute`](IConfigurationSectionAttribute.cs) (`Name`); the level of the section comes from the
kind of the attribute.

## Configurable types

[`IConfigurableTypeAttribute`](IConfigurableTypeAttribute.cs) makes a package a configurable type: the configuration
names it (its `Name` is the key of its section), configures it and switches it (opt-in, or opt-out when its `OptOut`
is true). **Nothing in this package implements it.**

```csharp
public interface IConfigurableTypeAttribute : IOptionalResourceGroupAttribute
{
    string Name { get; }
    bool OptOut => false;
    bool IOptionalResourceGroupAttribute.IsOptional => !OptOut;
}
```

- **The types drive, the names configure.** The members of a set are given by types; the name is an alias of its type
  **in the configuration only**, for readability: it is never a reference (no relation names it, no export or import
  uses it). A name is valid only when its type is a member of the configured set: it never brings its type in.
- **The name is explicit**, read on the decorated type only (not on its base classes): it is a contract of the
  configuration that must not depend on a type name. It is unique in its scope (a party, a client, the section of an
  owner...): the engine of the model that defines the configurable types defines the scopes and checks them.
- Only a package (a concrete `IResourceGroup`) is a configurable type, with at most one such attribute.

A configurable type is **opt-in** by default; an attribute whose types can be opt-out exposes `OptOut` as a named
argument (`[PartyFeature( "KeyManagement", OptOut = true )]`), an always opt-in kind keeps the default. The boolean
answers two questions with one declaration:

| | Membership of a set | Run time, no key | `"X": {}` | `"X": true` | `"X": false` |
|---|---|---|---|---|---|
| opt-in (`OptOut` false) | only when rooted (declared by the set, or required by a member) | off | configures, on | on | warning (redundant) |
| opt-out (`OptOut = true`) | by default | on | configures | warning (redundant) | off |

The membership is the optionality of the package: it lets an assembly offer more than what a party eventually uses,
and keeps the unused code out. `IConfigurableTypeAttribute` **is** an `IOptionalResourceGroupAttribute` (CK.ResourceSpace.Abstractions) whose
`IsOptional` is `!OptOut` (an opt-in type is optional): the engines read the optionality of every package, configurable
or not, by one rule (an implementation must not override `IsOptional`).

The singletons and the configurable real objects are not configurable types: they have no activation (a section, `true`
or no key: they apply with their defaults; `false` is an error).

### The options

The levels of the configuration that have configurable types (the party features and the client features, declared in
CK.AppBuilder.Abstractions) have options: an [`IConfigurableOption<TOwner>`](IConfigurableOption.cs) is a package
configured in the section of its owner, by its name, that applies to `TOwner` and to the owners derived from it. Its
attribute is an [`IConfigurableOptionAttribute`](IConfigurableOptionAttribute.cs): a configurable
type attribute (its name is its key in the section of its owner, opt-in unless its `OptOut` is true) whose
`OwnerKind` is the kind of owner of its level, and the embedded resource attribute that the ordering of the options
requires. Each level specializes both, and its engine orders, selects and creates the options of each owner.

## The configuration models

A **configuration model** is a concrete class that implements [`IConfigurationModel`](../ConfigurationModel/IConfigurationModel.cs):
its public settable properties, declared or inherited, are the keys of its section. A configurable type has one
configuration: the type itself when it is a model, otherwise the parameter of its public constructor whose type is a
model (at most one), otherwise its own decorated properties. A real object (`IRealObject`) is configurable only as its
own model. The generated code gives the owner its model, read and validated, instead of letting it read its
configuration, and the tools (the App builder, the configurator) know the section from the model's description:
CK.ConfigurationModel finds the configuration of a type (`ConfigurationOwner.TryGet`), builds the description by
reflection for the tools and generates it in the code of the engines for the run time. A property is a basic value, a
nested model (a list, a dictionary of named models), or an opaque `IConfiguration` described by the JSON Schema that
[`[ConfigurationSchema]`](ConfigurationSchemaAttribute.cs) names. [`[Compile]`, `[Init]` and `[Run]`](ConfigurationLevelAttribute.cs)
(the level, `Init` by default), `[ConfigurationSecret]` and `[ConfigurationPerDeployment]` decorate the properties of a
model (without a path: it is derived from the model). The build sees the `Compile` values only (the others at their
defaults), and the run time gets them from the generated code.

A model may validate what its types can't say: `IConfigurationModel.Validate` does nothing by default, an implementation
receives an [`IConfigurationValidationContext`](../ConfigurationModel/IConfigurationValidationContext.cs) (the `Path` of
its section, `Error` and `Warn`, messages in the invariant culture). A model that can be specialized declares `Validate`
as `public virtual`, and an override calls the base one. CK.ConfigurationModel reads, describes and validates the models.

## The configuration attributes

They describe the configuration of a configurable type, for the builder and the tools:

| Attribute | Declares |
|---|---|
| `[ConfigurationSection]` | The section of an App singleton (a key of the `"Singletons"` of the App): its model, its `[Compile]`, `[Init]` and `[Run]` properties, or the singleton itself when it is a configuration model (`IConfigurationModel`). |
| `[ConfigurableRealObject]` | The section of a configurable real object (a key of the `"RealObjects"` of the AppContext): the real object is its own model. |
| `[Compile]`, `[Init]`, `[Run]` | The level of a property (a `ConfigurationLevelAttribute`): when a model's value can be set, the highest level that the code of a section's property supports. A `"$LOCK"` lowers it. |
| `[ConfigurationLock]` | A restriction: a value of the section of a configurable type, locked at a level (with an optional value) in every party of a kind. |
| `[ConfigurationSecret]` | Values of the section of a configurable type that are secrets: their configuration is a handle (`ConfigurationSecret`). |
| `[ConfigurationPerDeployment]` | Values of the section of a configurable type (or, on an assembly, of the parties of a kind) that each deployment writes itself. |
| `[assembly: CentralConfigurationKey]` | A root key of the central configuration that an engine reads. |
| `[assembly: ConfigurationAnchor]` | A section of the host's configuration (a root key of an App) that the code of the assembly reads: free JSON, described by a JSON Schema (`SchemaUri`), or by a model (`ConfigurationAnchor<TModel>`). |

## The compiled configuration

The generated code of an App gives its host the [`CompiledConfiguration`](CompiledConfiguration.cs) of the App:

| Member | |
|---|---|
| `CompiledConfiguration.Values` | The values burnt by the build, by their path in the host's configuration (case insensitive): the values that a `"$LOCK"` (or a package's restriction) restricts to `Compile`. A null value burns an absent value. |
| `CompiledConfiguration.Locks` | The [`ConfigurationPathPattern`](ConfigurationPathPattern.cs)s of the paths that the build locks. |
| `CompiledConfiguration.IsLocked( path )` | Whether one of the `Locks` covers a path. |

A `ConfigurationPathPattern` is a pattern of a `"$LOCK"`: the `:` separated segments of a configuration path, where a
whole `*` segment matches a member and a whole `[*]` segment matches an array item (an index is refused: it is not an
identity). It covers the paths whose first segments it matches. The builder parses the `"$LOCK"`s with it, the run time
checks the configured values with it.
