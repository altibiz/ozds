using System.Collections.Concurrent;
using System.Reflection;
using Castle.DynamicProxy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Proxies.Internal;
using Microsoft.Extensions.Options;
using Ozds.Assets.Queries.Abstractions;
using Ozds.Data.Context;
using Ozds.Data.Entities.Abstractions;
using Ozds.Data.Extensions;
using Ozds.Data.Options;

namespace Ozds.Data.Reflection;

public sealed class EntityReflector : IAsyncDisposable
{
  private readonly Lazy<List<Type>> aggregateTypes;

  private readonly DataDbContext context;

  private readonly Assembly entitiesAssembly = typeof(EntityReflector).Assembly;

  private readonly string entitiesNamespace = "Ozds.Data.Entities";
#pragma warning disable S4487 // Unread "private" fields should be removed
  private readonly IDbContextFactory<DataDbContext> factory;
#pragma warning restore S4487 // Unread "private" fields should be removed

  private readonly Lazy<Dictionary<Type, Type>> measurementTypeToMeterType;
  private readonly Lazy<List<Type>> measurementTypes;

  private readonly Lazy<Dictionary<Type, Type>> meterTypeToAggregateType;

  private readonly Lazy<Dictionary<Type, Type>> meterTypeToMeasurementType;

  private readonly Lazy<
    Dictionary<Type, Type>
  > meterTypeToMeasurementValidatorType;

  private readonly Lazy<List<Type>> meterTypes;

  private readonly ConcurrentDictionary<string, Type> nameToTypeCache = new();

  private readonly IOptions<OzdsDataOptions> options;

  private readonly ConcurrentDictionary<string, Type> tableToTypeCache = new();

  private readonly ITypeQueries typeQueries;

  private readonly ConcurrentDictionary<Type, string> typeToNameCache = new();

  private readonly ConcurrentDictionary<Type, string> typeToTableCache = new();

  public EntityReflector(
    IDbContextFactory<DataDbContext> factory,
    ITypeQueries typeQueries,
    IOptions<OzdsDataOptions> options
  )
  {
    this.factory = factory;
    this.typeQueries = typeQueries;
    this.options = options;

    context = factory.CreateDbContext();

    aggregateTypes = new Lazy<List<Type>>(() =>
      context
        .Model.GetEntityTypes()
        .Where(x =>
          x.ClrType.IsAssignableTo(typeof(IAggregateEntity))
          && !x.ClrType.IsAbstract
          && !x.ClrType.IsGenericType
        )
        .Select(x => x.ClrType)
        .ToList()
    );

    measurementTypes = new Lazy<List<Type>>(() =>
      context
        .Model.GetEntityTypes()
        .Where(x =>
          x.ClrType.IsAssignableTo(typeof(IMeasurementEntity))
          && !x.ClrType.IsAssignableTo(typeof(IAggregateEntity))
          && !x.ClrType.IsAbstract
          && !x.ClrType.IsGenericType
        )
        .Select(x => x.ClrType)
        .ToList()
    );

    meterTypes = new Lazy<List<Type>>(() =>
      context
        .Model.GetEntityTypes()
        .Where(x =>
          x.ClrType.IsAssignableTo(typeof(IMeterEntity))
          && !x.ClrType.IsAbstract
          && !x.ClrType.IsGenericType
        )
        .Select(x => x.ClrType)
        .ToList()
    );

    measurementTypeToMeterType = new Lazy<Dictionary<Type, Type>>(() =>
      aggregateTypes
        .Value.Concat(measurementTypes.Value)
        .ToDictionary(
          x => x,
          x =>
            x.GetProperty("Meter")?.PropertyType
            ?? throw new InvalidOperationException(
              $"No meter property found for {x.Name}."
            )
        )
    );

    meterTypeToAggregateType = new Lazy<Dictionary<Type, Type>>(() =>
      measurementTypeToMeterType
        .Value.Where(x => x.Key.IsAssignableTo(typeof(IAggregateEntity)))
        .ToDictionary(x => x.Value, x => x.Key)
    );

    meterTypeToMeasurementType = new Lazy<Dictionary<Type, Type>>(() =>
      measurementTypeToMeterType
        .Value.Where(x => !x.Key.IsAssignableTo(typeof(IAggregateEntity)))
        .ToDictionary(x => x.Value, x => x.Key)
    );

    meterTypeToMeasurementValidatorType = new Lazy<Dictionary<Type, Type>>(() =>
      MeterTypes.ToDictionary(
        x => x,
        x =>
          x.GetProperty("MeasurementValidator")?.PropertyType
          ?? throw new InvalidOperationException(
            $"No measurement validator property found for {x.Name}."
          )
      )
    );
  }

  private static Type Unproxy(Type assumedProxyType)
  {
    return
      ProxyUtil.IsProxyType(assumedProxyType)
      && assumedProxyType.BaseType is { } baseType
      ? baseType
      : assumedProxyType;
  }

  public List<Type> AggregateTypes
  {
    get { return aggregateTypes.Value; }
  }

  public List<Type> MeasurementTypes
  {
    get { return measurementTypes.Value; }
  }

  public List<Type> MeterTypes
  {
    get { return meterTypes.Value; }
  }

  public ValueTask DisposeAsync()
  {
    return context.DisposeAsync();
  }

  public string ResolveEntityTable(Type entityType)
  {
    if (typeToTableCache.TryGetValue(entityType, out var name))
    {
      return name;
    }

    var type = Unproxy(entityType);

    if (options.Value.SelfContainedReflection)
    {
      try
      {
        name =
          context.GetTableName(type)
          ?? throw new InvalidOperationException("Table name not found");
      }
      catch
      {
        name = type.Name;
      }
    }
    else
    {
      name =
        context.GetTableName(type)
        ?? throw new InvalidOperationException("Table name not found");
    }

    typeToTableCache.TryAdd(entityType, name);

    return name;
  }

  public string ResolveEntityName(Type entityType)
  {
    var type = Unproxy(entityType);

    if (type.Namespace == null || !type.Namespace.StartsWith(entitiesNamespace))
    {
      throw new InvalidOperationException("Entity type not found");
    }

    if (typeToNameCache.TryGetValue(type, out var name))
    {
      return name;
    }

    name = typeQueries.ResolveHumanFriendlyTypeName(type);
    typeToNameCache.TryAdd(type, name);

    return name;
  }

  public Type ResolveEntityTypeFromTable(string name)
  {
    if (tableToTypeCache.TryGetValue(name, out var type))
    {
      return type;
    }

    type =
      context
        .Model.GetEntityTypes()
        .FirstOrDefault(entity => entity.GetTableName() == name)
        ?.ClrType
      ?? throw new InvalidOperationException("Entity type not found");

    tableToTypeCache.TryAdd(name, type);

    return type;
  }

  public Type ResolveEntityTypeFromName(string name)
  {
    if (nameToTypeCache.TryGetValue(name, out var type))
    {
      return type;
    }

    type =
      typeQueries.ResolveTypeFromHumanFriendlyName(
        entitiesAssembly,
        entitiesNamespace,
        name
      ) ?? throw new InvalidOperationException("Entity type not found");

    nameToTypeCache.TryAdd(name, type);

    return type;
  }

  public Type ResolveMeasurementMeterType(Type measurementType)
  {
    return measurementTypeToMeterType.Value[Unproxy(measurementType)];
  }

  public Type ResolveMeterMeasurementType(
    Type meterType,
    bool aggregate = false
  )
  {
    return (
      aggregate ? meterTypeToAggregateType : meterTypeToMeasurementType
    ).Value[Unproxy(meterType)];
  }

  public Type ResolveMeterMeasurementValidatorType(Type meterType)
  {
    return meterTypeToMeasurementValidatorType.Value[Unproxy(meterType)];
  }
}
