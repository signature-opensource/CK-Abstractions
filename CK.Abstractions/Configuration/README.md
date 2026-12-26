# The configuration

The declarations of the CKomposable configuration: what a package declares so that it can be configured (a configurable
type: a configurable real object, a configurable singleton, a configurable package and its options), the model of its
configuration and the attributes that describe it, and what the generated code of an App gives its host (the values and
locks burnt by the build). Like the rest of CK.Abstractions, they hold almost no logic: the App builder, the engines and
the tools (the configurator) give them their meaning.

The models are in [ConfigurationModel](../ConfigurationModel), the rest in this folder. Everything is in the `CK.Core`
namespace.

## Configurable types

A **configurable type** is a type that the configuration names and configures: its attribute is an
[`IConfigurableTypeAttribute`](IConfigurableTypeAttribute.cs), whose `Name` is the key of its section.

| Configurable type | Declared by | Configured by | Activation |
|---|---|---|---|
| A configurable real object | [`IConfigurableRealObject`](IConfigurableRealObject.cs), [`[ConfigurableRealObject( "Name" )]`](ConfigurableRealObjectAttribute.cs) | its AppContext: the root key `"Name"` | none |
| A configurable singleton | [`IConfigurableSingletonAutoService`](IConfigurableSingletonAutoService.cs), [`[ConfigurableSingleton( "Name" )]`](ConfigurableSingletonAttribute.cs) | its App: the root key `"Name"` | none |
| A configurable package | an [`IConfigurablePackageAttribute`](IConfigurablePackageAttribute.cs) of a level that a component defines (a party feature, a client feature, their options) | the level: a party, a client, the section of its owner | opt-in, or opt-out |

- **The types drive, the names configure.** The members of a set are given by types; the name is an alias of its type
  **in the configuration only**, for readability: it is never a reference (no relation names it, no export or import
  uses it). A name never brings its type in the App: it is valid only when its type is a member of the App. Below the
  App, the engine of a level may make a declared configurable package a root of the set of its scope: the declared
  features of a client (and their enabled options) are roots of the set of the client.
- **A space** (`IConfigurableTypeAttribute.Space`, see [`ISpaceKindAttribute`](../Core/ISpaceKindAttribute.cs)): a
  client feature declares the space of the types that it handles; a client has the types of a space through it.
- **A name** is an identifier (letters, digits and dots, starting with a letter), compared case insensitively and unique
  in its scope. A type has at most one configurable type attribute.

## The core kinds: configuration objects

A configurable real object and a configurable singleton have the same shape: a **dependency-free configuration object**
that is its own configuration model (`IConfigurationModel`: its public settable properties are the keys of its section,
their initializers are its defaults), with a public parameterless constructor. The behavior lives in what depends on it,
that receives it configured.

For instance (two types of packages that depend on this one):

```csharp
[ConfigurableSingleton( "Globalization" )]
public sealed class GlobalizationConfiguration : IConfigurableSingletonAutoService
{
    [Compile]
    public IReadOnlyList<string> ActiveCultures { get; init; } = [];
}

[ConfigurableRealObject( "SqlServer" )]
public class SqlServerConfiguration : IConfigurableRealObject { ... }
```

- **No activation:** it applies when its type is in the type set, with its defaults without a section; `"Name": false`
  is an error.
- **Its section is a root key:** of the "ckonf.json" of its AppContext for a configurable real object (next to `"App"`
  or `"Apps"`), of its App for a configurable singleton, and the same root key in the configuration of the host. In a
  host, the real objects and the singletons share the root: a name is unique among them, and it can't be a structural
  key (`"Types"`, `"App"`...).
- **Specialization:** the attribute is inherited, the name comes from the base that declares it (declaring it again on a
  specialization is an error). Its model is its most specialized type in a type set: the only leaf class derived from
  the decorated one (two leaves are an error; the class must be concrete). A configurable real object is read and
  validated with the most specialized type of its whole AppContext (the leaves of its Apps are on one chain of
  specializations), each host receives the keys of its own type only. A configurable singleton is per App.
- **At run time,** the generated code sets its start values from the configuration of the host and validates it before
  anyone gets it: an invalid value fails the start of the host. Its `[Compile]` values are the ones that the build burnt.
- **Its engine side,** if any, is the implementation of an engine attribute that it carries: its actions read its
  configuration from the engine run (the Compile view, or for a configurable real object the whole model with the
  values of the build, for an action on the external world at build time).

## The configurable packages

[`IConfigurablePackageAttribute`](IConfigurablePackageAttribute.cs) makes a package (a concrete `IResourceGroup`) a
configurable type that the configuration also switches: opt-in, or opt-out when its `OptOut` is true. **Nothing in this
package implements it:** the levels of the configuration that a component defines below an App have such types (the
party features and the client features of CK.AppIdentity for instance, declared in CK.AppIdentity.Abstractions).

```csharp
public interface IConfigurablePackageAttribute : IConfigurableTypeAttribute, IOptionalResourceGroupAttribute
{
    bool OptOut => false;
    bool IOptionalResourceGroupAttribute.IsOptional => !OptOut;
}
```

- **The name is explicit**, read on the decorated type only (not on its base classes): it is a contract of the
  configuration that must not depend on a type name. It is unique in its scope (a party, a client, the section of an
  owner...): the engine of the model that defines the configurable packages defines the scopes and checks them.
- Only a package (a concrete `IResourceGroup`) is a configurable package.

A configurable package is **opt-in** by default; an attribute whose packages can be opt-out exposes `OptOut` as a named
argument (`[PartyFeature( "KeyManagement", OptOut = true )]`), an always opt-in kind keeps the default. The boolean
answers two questions with one declaration:

| | Membership of a set | Run time, no key | `"X": {}` | `"X": true` | `"X": false` |
|---|---|---|---|---|---|
| opt-in (`OptOut` false) | only when rooted (declared by the set, or required by a member) | off | configures, on | on | warning (redundant) |
| opt-out (`OptOut = true`) | by default | on | configures | warning (redundant) | off |

The membership is the optionality of the package: it lets an assembly offer more than what a party eventually uses,
and keeps the unused code out. `IConfigurablePackageAttribute` **is** an `IOptionalResourceGroupAttribute`
(CK.ResourceSpace.Abstractions) whose `IsOptional` is `!OptOut` (an opt-in package is optional): the engines read the
optionality of every package, configurable or not, by one rule (an implementation must not override `IsOptional`).

### The options

The levels that have configurable packages have options: an [`IConfigurableOption<TOwner>`](IConfigurableOption.cs) is a
package configured in the section of its owner, by its name, that applies to `TOwner` and to the owners derived from it.
Its attribute is an [`IConfigurableOptionAttribute`](IConfigurableOptionAttribute.cs): a configurable package attribute
(its name is its key in the section of its owner, opt-in unless its `OptOut` is true) whose `OwnerKind` is the kind of
owner of its level, and the embedded resource attribute that the ordering of the options requires. Each level
specializes both, and its engine orders, selects and creates the options of each owner.

### The section kinds and the slots

A configurable package of a level that a component defines is configured in a **slot** of its owner's model: the
features of a party are keys of the party (`"Local": { "HttpEndpoint": { ... } }`), not properties of its model. The
section of such a model has **section kinds** (strings that the level defines); a model declares them with
[`[ConfigurationSectionKinds( kinds )]`](ConfigurationSectionKindsAttribute.cs) on a property (a `ConfigurationSlots`
of CK.ConfigurationReader) that receives the keys of its section that it doesn't describe: its slots; a slot is `true`,
`false` or a section. A configurable type says where its section is: its attribute's `ParentSectionKind` (the section
kind of its parent; null by default: a configurable real object, a configurable singleton, an option) and `SectionKey`
(its key in that section, its `Name` by default).

```csharp
public sealed class LocalPartyConfiguration : IConfigurationModel
{
    public string? PublicUrl { get; init; }

    [ConfigurationSectionKinds( "Party", "Local" )]
    public ConfigurationSlots Features { get; init; } = ...;
}
```

The kinds are strings that the level defines (CK.AppIdentity: `"Party"`, `"Local"`, `"Remote"`, `"Client"`). So any
reader checks a slot without knowing the level: its key is the `SectionKey` of a configurable type of the set whose
`ParentSectionKind` is one of the model's, and its section is read with that type's model. The owner of the model reads its slots
(a party reads its features).

### The entries

A section whose keys are names, each one an instance of the same model (the clients of a party:
`"PartyClient": { "App": { ... }, "MiniApp": { ... } }`), is read by a model that declares its **entries** with
[`[ConfigurationEntries]`](ConfigurationEntriesAttribute.cs) on an `IReadOnlyDictionary<string, TModel>` property: it
receives the keys of the section that the model doesn't describe, each one read as a `TModel`. The entries are the twin of
the slots (configurable types by kind, there; named instances of one model, here): a model has one or the other, never
both, and the property is no key.

### The "Defaults"

`"Defaults"` is a reserved key at any level of a configuration: a bag of values for the sections below it, pulled by
their readers. A key of a section that the section doesn't have is looked up in the `"Defaults"` of its ancestors, the
nearest first (CK.ConfigurationReader reads the models this way, with the rules of each kind of property). A
`"Defaults"` has no model: the readers check what they pull, and a value that nobody pulls is reported once.

A model chooses its [`DefaultsMode`](../ConfigurationModel/DefaultsMode.cs) with
[`[ConfigurationModel]`](../ConfigurationModel/ConfigurationModelAttribute.cs), and a property that differs from its model
with [`[ConfigurationDefaults]`](ConfigurationDefaultsAttribute.cs):

| `DefaultsMode` | |
|---|---|
| `MergeKeyByKey` | The default: the `"Defaults"` complete the section key by key. |
| `Nearest` | The nearest level that has the section gives all of it. For keys that make sense together only (a set and its exclusions). |
| `None` | The own section only: a value in a `"Defaults"` is an error. For an identity, a structure, a setting that each section must write (a security setting). |

```csharp
[ConfigurationModel( Defaults = DefaultsMode.None )]
public sealed class KeyManagementConfiguration : IConfigurationModel
{
    public string? RecoveryPublicKey { get; init; }

    [ConfigurationDefaults( DefaultsMode.MergeKeyByKey )]
    public TimeSpan? MaxClockOffset { get; init; }
}
```

## The configuration models

A **configuration model** is a concrete class that implements [`IConfigurationModel`](../ConfigurationModel/IConfigurationModel.cs),
its only marker, and that is decorated by convention with `[ConfigurationModel]` (empty most of the time: it holds the options
of the model). A configurable real object and a configurable singleton already have their own attribute. In a model,
its public settable properties, declared or inherited, are the keys of its section. A configurable type has one
configuration: the type itself when it is a model (a configurable real object, a configurable singleton), otherwise the
parameter of its public constructor whose type is a model (at most one). The generated code gives the owner its model,
read and validated, instead of letting it read its configuration, and the tools (the App builder, the configurator) know
the section from the model's description: CK.ConfigurationReader finds the configuration of a type
(`ConfigurationOwner.TryGet`), builds the description by reflection for the tools and generates it in the code of the
engines for the run time. A property is a basic value, a nested model (a list, a dictionary of named models), or an
opaque section (typed `IConfiguration`, `IConfigurationSection` or `ImmutableConfigurationSection`: its value is the
`ImmutableConfigurationSection` read), described by the JSON Schema that
[`[ConfigurationSchema]`](ConfigurationSchemaAttribute.cs) names. [`[Compile]`, `[Init]` and `[Run]`](ConfigurationLevelAttribute.cs) (the level, `Init` by default) and
`[ConfigurationPerDeployment]` decorate the properties of a model (without a path: it is derived from the model); a
secret is a property whose type is [`ConfigurationSecretValue`](ConfigurationSecretValue.cs): the type says it. The build sees the `Compile` values only (the others at their defaults), and the run time gets
them from the generated code.

A secret is never written in a configuration file: its place holds a handle, `{ "$SECRET": "<Name>" }` (or
`{ "$SECRET?": "<Name>" }` for a secret that may be missing), that the host resolves at start from the configuration key
`"Secrets:<Name>"` of any source (environment variables, a vault, a folder of secret files; `#Dev/Secrets.json` in
development): see
[`ConfigurationSecret`](ConfigurationSecret.cs). A handle may have a development default,
`{ "$SECRET": "<Name>", "$DEV_DEFAULT": "<value>" }`: a known, risk-free value (a public test secret, an Integrated
Security connection string) that the development uses when no source gives the secret, so that a fresh clone runs
without its `#Dev/Secrets.json`. A deployment never uses it: the secret stays required there. A property may declare
its template ([`[ConfigurationDevDefault]`](ConfigurationDevDefaultAttribute.cs), with `{Domain}`, `{AppContext}`,
`{App}` and `{Entry}`): the builder of the development writes it for a handle that has none.

In the configuration of a solution, a handle's name is usually automatic, `{ "$SECRET": "(auto)" }`: the builder
replaces it by the environment, the domain and the path of the property (`Dev:Sample:Auth3:Control:SqlServer:...`,
unique on a machine); a chosen name shares a secret. The code decides whether a secret may be missing: the builder writes
`"$SECRET?"` for a nullable property, so a solution's configuration writes `"$SECRET"` only, never a plain value.

A model may validate what its types can't say: `IConfigurationModel.Validate` does nothing by default, an implementation
receives an [`IConfigurationValidationContext`](../ConfigurationModel/IConfigurationValidationContext.cs) (the `Path` of
its section, `Error` and `Warn`, messages in the invariant culture). A model that can be specialized declares `Validate`
as `public virtual`, and an override calls the base one. CK.ConfigurationReader reads, describes and validates the models.

## The configuration attributes

They describe the configuration of a configurable type, for the builder and the tools:

| Attribute | Declares |
|---|---|
| `[ConfigurableRealObject]` | A configurable real object: the name of its section, a root key of its AppContext. |
| `[ConfigurableSingleton]` | A configurable singleton: the name of its section, a root key of its App. |
| `[Compile]`, `[Init]`, `[Run]` | The level of a property of a model (a `ConfigurationLevelAttribute`): when its value can be set. A `"$LOCK"` lowers it. |
| `[ConfigurationSectionKinds]` | The section kinds of a model: the property that receives the keys it doesn't describe (its slots), the sections of the configurable types whose parent section kind is one of them. |
| `[ConfigurationEntries]` | The entries of a model: the property that receives the keys it doesn't describe, each one an instance of the model of its dictionary. |
| `[ConfigurationModel]` | The options of a model: how the `"Defaults"` above its section complete it (`DefaultsMode`). |
| `[ConfigurationDefaults]` | The `DefaultsMode` of a property, when it is not the one of its model. |
| `[ConfigurationTypeNames]` | A list of strings of a model that holds type names (`"Acme.IOrderCommand, Acme"`, `"*, Acme"`): a string is one entry, never split on its commas; the tools know its items are type names. |
| `[ConfigurationRequired]` | A property of a model required in the configuration, like a C# `required` one, without the C# rule on its creation: for a model that the engine creates before it receives its values (a configurable real object). |
| `[ConfigurationBuildOutput]` | A `[Compile]` property of a model that the build writes, never the configuration: the build refuses a configuration that writes it, the tools don't show it. |
| `[ConfigurationLock]` | A restriction by where a section is: a value of the section of a configurable package, locked at a level (with an optional value) in every anchor of a section kind (the kinds that the builder contributors declare). |
| `[ConfigurationDevDefault]` | The template of the development default of a secret (a `ConfigurationSecretValue` property): the builder of the development writes it for a handle that has none. |
| `[ConfigurationPerDeployment]` | A value that each deployment writes itself: a property of a model, or by where it is (a path that starts with a section kind) on a configurable package or, for the anchors themselves, on an assembly. |
| `[assembly: CentralConfigurationKey]` | A root key of the central configuration that an engine reads. |
| `[assembly: ConfigurationHostSection]` | A section of the host's configuration (a root key of an App) that the code of the assembly reads: free JSON, described by a JSON Schema (`SchemaUri`), or by a model (`ConfigurationHostSection<TModel>`). |

## The compiled configuration

[`ICKomposableMap`](ICKomposableMap.cs) is the entry point of the generated code of an App: the engine implements it,
and the host loads it before anything else (before its configuration and its DI container).

Through it, the generated code of an App gives its host the [`CompiledConfiguration`](CompiledConfiguration.cs) of the
App (`ICKomposableMap.CompiledConfiguration`):

| Member | |
|---|---|
| `CompiledConfiguration.Values` | The values burnt by the build, by their path in the host's configuration (case insensitive): the values that a `"$LOCK"` (or a package's restriction) restricts to `Compile`. A null value burns an absent value. |
| `CompiledConfiguration.Locks` | The [`ConfigurationPathPattern`](ConfigurationPathPattern.cs)s of the paths that the build locks. |
| `CompiledConfiguration.IsLocked( path )` | Whether one of the `Locks` covers a path. |

The map also configures the host: `ICKomposableMap.ConfigureHost( builder )` runs the calls that the engines of the
App's packages generated (CK.AppIdentity initializes the identity of the application from its configured singleton).
The host calls it once its services are registered, before it is built; without such calls, it does nothing. A call
that logs uses the monitor of the builder (`GetBuilderMonitor()` of CK.Monitoring.Hosting). No package of the App registers a callback at run time: the calls are code generated by the build.

The map also gives the .NET environment of the host: `ICKomposableMap.EnvironmentName`, set by the build (CK.AppIdentity
sets the environment of the party of a deployment build: `Sample/$Front/#Production` is `Production`), null otherwise.
The host uses it when its process gives none (the command line or the environment variables of .NET): CK.AppHost does
it, before the host's builder is created.

A `ConfigurationPathPattern` is a pattern of a `"$LOCK"`: the `:` separated segments of a configuration path, where a
whole `*` segment matches a member and a whole `[*]` segment matches an array item (an index is refused: it is not an
identity). It covers the paths whose first segments it matches. The builder parses the `"$LOCK"`s with it, the run time
checks the configured values with it.
