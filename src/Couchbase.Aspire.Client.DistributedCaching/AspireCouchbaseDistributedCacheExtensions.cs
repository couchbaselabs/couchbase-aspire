using Couchbase;
using Couchbase.Aspire.Client;
using Couchbase.Aspire.Client.DistributedCaching;
using Couchbase.Extensions.Caching;
using Couchbase.Extensions.DependencyInjection;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Provides extension methods for adding Couchbase distributed caching services to an <see cref="IHostApplicationBuilder"/>.
/// </summary>
public static class AspireCouchbaseDistributedCacheExtensions
{
    /// <summary>
    /// Adds Couchbase distributed caching services, <see cref="IDistributedCache"/> and <see cref="ICouchbaseCache"/>, in the services
    /// provided by the <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder" /> to read config from and add services to.</param>
    /// <param name="connectionName">A name used to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureSettings">An optional method that can be used for customizing the <see cref="CouchbaseClientSettings"/>. It's invoked after the settings are read from the configuration.</param>
    /// <param name="configureClusterOptions">An optional method that can be used for customizing the <see cref="ClusterOptions"/>. It's invoked after the options are read from the configuration.</param>
    /// <remarks>Reads the configuration from "Aspire:Couchbase:Client" section.</remarks>
    public static void AddCouchbaseDistributedCache(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<CouchbaseClientSettings>? configureSettings = null,
        Action<ClusterOptions>? configureClusterOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(connectionName);

        builder.AddCouchbaseClientBuilder(connectionName, configureSettings, configureClusterOptions)
            .WithDistributedCache();
    }

    /// <summary>
    /// Adds Couchbase distributed caching services, <see cref="IDistributedCache"/> and <see cref="ICouchbaseCache"/>, in the services
    /// provided by the <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder" /> to read config from and add services to.</param>
    /// <param name="name">The name of the component, which is used as the <see cref="ServiceDescriptor.ServiceKey"/> of the service and also to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureSettings">An optional method that can be used for customizing the <see cref="CouchbaseClientSettings"/>. It's invoked after the settings are read from the configuration.</param>
    /// <param name="configureClusterOptions">An optional method that can be used for customizing the <see cref="ClusterOptions"/>. It's invoked after the options are read from the configuration.</param>
    /// <remarks>Reads the configuration from "Aspire:Couchbase:Client:{name}" section.</remarks>
    public static void AddKeyedCouchbaseDistributedCache(
        this IHostApplicationBuilder builder,
        string name,
        Action<CouchbaseClientSettings>? configureSettings = null,
        Action<ClusterOptions>? configureClusterOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(name);

        builder.AddKeyedCouchbaseClientBuilder(name, configureSettings, configureClusterOptions)
            .WithKeyedDistributedCache(name);
    }

    /// <summary>
    /// Configures the Couchbase client to also provide distributed caching services through <see cref="IDistributedCache"/>
    /// and <see cref="ICouchbaseCache"/>.
    /// </summary>
    /// <param name="builder">The <see cref="AspireCouchbaseClientBuilder"/> to configure.</param>
    /// <param name="configureOptions">An optional method that can be used for customizing the <see cref="CouchbaseCacheOptions"/>.</param>
    /// <returns>The <see cref="AspireCouchbaseClientBuilder"/> for method chaining.</returns>
    /// <example>
    /// The following example creates an IDistributedCache service using the Couchbase client connection named "couchbase".
    /// <code lang="csharp">
    /// var builder = WebApplication.CreateBuilder(args);
    ///
    /// builder.AddCouchbaseClientBuilder("couchbase")
    ///        .WithDistributedCache();
    /// </code>
    /// The created IDistributedCache service can then be resolved from an IServiceProvider:
    /// <code lang="csharp">
    /// IServiceProvider serviceProvider = builder.Services.BuildServiceProvider();
    ///
    /// var cache = serviceProvider.GetRequiredService&lt;IDistributedCache&gt;();
    /// </code>
    /// </example>
    public static AspireCouchbaseClientBuilder WithDistributedCache(
        this AspireCouchbaseClientBuilder builder,
        Action<CouchbaseCacheOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithDistributedCacheCore(serviceKey: null, configureOptions);
    }

    /// <summary>
    /// Configures the Couchbase client to also provide distributed caching services through <see cref="IDistributedCache"/>
    /// and <see cref="ICouchbaseCache"/>.
    /// </summary>
    /// <param name="builder">The <see cref="AspireCouchbaseClientBuilder"/> to configure.</param>
    /// <param name="name">The name of the component, which is used as the <see cref="ServiceDescriptor.ServiceKey"/> of the service and also to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureOptions">An optional method that can be used for customizing the <see cref="CouchbaseCacheOptions"/>.</param>
    /// <returns>The <see cref="AspireCouchbaseClientBuilder"/> for method chaining.</returns>
    /// <example>
    /// The following example creates an IDistributedCache service using the Couchbase client connection named "couchbase".
    /// <code lang="csharp">
    /// var builder = WebApplication.CreateBuilder(args);
    ///
    /// builder.AddCouchbaseClientBuilder("couchbase")
    ///        .WithDistributedCache();
    /// </code>
    /// The created IDistributedCache service can then be resolved from an IServiceProvider:
    /// <code lang="csharp">
    /// IServiceProvider serviceProvider = builder.Services.BuildServiceProvider();
    ///
    /// var cache = serviceProvider.GetRequiredService&lt;IDistributedCache&gt;();
    /// </code>
    /// </example>
    public static AspireCouchbaseClientBuilder WithKeyedDistributedCache(
        this AspireCouchbaseClientBuilder builder,
        string name,
        Action<CouchbaseCacheOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(name);

        return WithDistributedCacheCore(builder, name, configureOptions);
    }

    private static AspireCouchbaseClientBuilder WithDistributedCacheCore(
        this AspireCouchbaseClientBuilder builder,
        string? serviceKey,
        Action<CouchbaseCacheOptions>? configureOptions = null)
    {
        ICouchbaseCacheBucketProvider CacheBucketProviderFactory(IServiceProvider sp)
        {
            // Resolve the appropriate IBucketProvider based on the service key

            var bucketServiceKey = builder.ServiceKey;
            var bucketProvider = bucketServiceKey is null
                ? sp.GetRequiredService<IBucketProvider>()
                : sp.GetRequiredKeyedService<IBucketProvider>(bucketServiceKey);

            var options = sp.GetRequiredService<IOptionsMonitor<CouchbaseCacheOptions>>();

            return new AspireCouchbaseCacheBucketProvider(bucketProvider, options.Get(serviceKey));
        }

        void ConfigureOptions(CouchbaseCacheOptions options)
        {
            // Default to the bucket name from the Couchbase client settings, if provided
            if (builder.Settings.BucketName is string bucketName)
            {
                options.BucketName = bucketName;
            }

            // Allow further configuration
            configureOptions?.Invoke(options);
        }

        if (serviceKey is null)
        {
            builder.HostBuilder.Services.TryAddSingleton(CacheBucketProviderFactory);
            builder.HostBuilder.Services.AddDistributedCouchbaseCache(ConfigureOptions);
        }
        else
        {
            builder.HostBuilder.Services.TryAddKeyedSingleton(serviceKey,
                (sp, _) => CacheBucketProviderFactory(sp));

            builder.HostBuilder.Services.AddKeyedDistributedCouchbaseCache(serviceKey, ConfigureOptions);
        }

        return builder;
    }

    // The opinionated hybrid cache registration assumes that the distributed cache and hybrid cache are
    // both registered with the same service key (or no service key). If a more complex configuration
    // is desired, the consumer may register the hybrid cache themselves, use the ApplyCouchbaseDefaults method
    // to set the options, and add the serializer factory manually.
    //
    // i.e.
    //
    // builder.AddKeyedCouchbaseDistributedCache("cache-bucket");
    // builder.Services.AddHybridCache(options =>
    //    {
    //        options.DistributedCacheServiceKey = "cache-bucket";
    //        options.ApplyCouchbaseDefaults();
    //    })
    //    .AddSerializerFactory<CouchbaseCacheSerializerFactory>();

    /// <summary>
    /// Adds Couchbase distributed caching services, <see cref="IDistributedCache"/> and <see cref="ICouchbaseCache"/>, and
    /// hybrid caching services, <see cref="HybridCache"/>, in the services provided by the <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder" /> to read config from and add services to.</param>
    /// <param name="connectionName">A name used to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureSettings">An optional method that can be used for customizing the <see cref="CouchbaseClientSettings"/>. It's invoked after the settings are read from the configuration.</param>
    /// <param name="configureClusterOptions">An optional method that can be used for customizing the <see cref="ClusterOptions"/>. It's invoked after the options are read from the configuration.</param>
    /// <param name="configureHybridCacheOptions">An optional method that can be used for customizing the <see cref="HybridCacheOptions"/>.</param>
    /// <remarks>Reads the configuration from "Aspire:Couchbase:Client" section.</remarks>
    public static void AddCouchbaseHybridCache(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<CouchbaseClientSettings>? configureSettings = null,
        Action<ClusterOptions>? configureClusterOptions = null,
        Action<HybridCacheOptions>? configureHybridCacheOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(connectionName);

        builder.AddCouchbaseClientBuilder(connectionName, configureSettings, configureClusterOptions)
            .WithHybridCache(configureHybridCacheOptions: configureHybridCacheOptions);
    }

    /// <summary>
    /// Adds Couchbase distributed caching services, <see cref="IDistributedCache"/> and <see cref="ICouchbaseCache"/>, and
    /// hybrid caching services, <see cref="HybridCache"/>, in the services provided by the <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IHostApplicationBuilder" /> to read config from and add services to.</param>
    /// <param name="name">The name of the component, which is used as the <see cref="ServiceDescriptor.ServiceKey"/> of the service and also to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureSettings">An optional method that can be used for customizing the <see cref="CouchbaseClientSettings"/>. It's invoked after the settings are read from the configuration.</param>
    /// <param name="configureClusterOptions">An optional method that can be used for customizing the <see cref="ClusterOptions"/>. It's invoked after the options are read from the configuration.</param>
    /// <param name="configureHybridCacheOptions">An optional method that can be used for customizing the <see cref="HybridCacheOptions"/>.</param>
    /// <remarks>Reads the configuration from "Aspire:Couchbase:Client:{name}" section.</remarks>
    public static void AddKeyedCouchbaseHybridCache(
        this IHostApplicationBuilder builder,
        string name,
        Action<CouchbaseClientSettings>? configureSettings = null,
        Action<ClusterOptions>? configureClusterOptions = null,
        Action<HybridCacheOptions>? configureHybridCacheOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(name);

        builder.AddKeyedCouchbaseClientBuilder(name, configureSettings, configureClusterOptions)
            .WithKeyedHybridCache(name, configureHybridCacheOptions: configureHybridCacheOptions);
    }

    /// <summary>
    /// Configures the Couchbase client to also provide distributed caching services through <see cref="IDistributedCache"/>
    /// and <see cref="ICouchbaseCache"/> and hybrid caching through <see cref="HybridCache"/>.
    /// </summary>
    /// <param name="builder">The <see cref="AspireCouchbaseClientBuilder"/> to configure.</param>
    /// <param name="configureDistributedCacheOptions">An optional method that can be used for customizing the <see cref="CouchbaseCacheOptions"/>.</param>
    /// <param name="configureHybridCacheOptions">An optional method that can be used for customizing the <see cref="HybridCacheOptions"/>.</param>
    /// <returns>The <see cref="AspireCouchbaseClientBuilder"/> for method chaining.</returns>
    /// <example>
    /// The following example creates an IDistributedCache and HybridCache service using the Couchbase client connection named "couchbase".
    /// <code lang="csharp">
    /// var builder = WebApplication.CreateBuilder(args);
    ///
    /// builder.AddCouchbaseClientBuilder("couchbase")
    ///        .WithHybridCache();
    /// </code>
    /// The created HybridCache service can then be resolved from an IServiceProvider:
    /// <code lang="csharp">
    /// IServiceProvider serviceProvider = builder.Services.BuildServiceProvider();
    ///
    /// var cache = serviceProvider.GetRequiredService&lt;HybridCache&gt;();
    /// </code>
    /// </example>
    public static AspireCouchbaseClientBuilder WithHybridCache(
        this AspireCouchbaseClientBuilder builder,
        Action<CouchbaseCacheOptions>? configureDistributedCacheOptions = null,
        Action<HybridCacheOptions>? configureHybridCacheOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return WithHybridCacheCore(builder, serviceKey: null, configureDistributedCacheOptions, configureHybridCacheOptions);
    }

    /// <summary>
    /// Configures the Couchbase client to also provide distributed caching services through <see cref="IDistributedCache"/>
    /// and <see cref="ICouchbaseCache"/> and hybrid caching through <see cref="HybridCache"/>.
    /// </summary>
    /// <param name="builder">The <see cref="AspireCouchbaseClientBuilder"/> to configure.</param>
    /// <param name="name">The name of the component, which is used as the <see cref="ServiceDescriptor.ServiceKey"/> of the service and also to retrieve the connection string from the ConnectionStrings configuration section.</param>
    /// <param name="configureDistributedCacheOptions">An optional method that can be used for customizing the <see cref="CouchbaseCacheOptions"/>.</param>
    /// <param name="configureHybridCacheOptions">An optional method that can be used for customizing the <see cref="HybridCacheOptions"/>.</param>
    /// <returns>The <see cref="AspireCouchbaseClientBuilder"/> for method chaining.</returns>
    /// <example>
    /// The following example creates an IDistributedCache and HybridCache service using the Couchbase client connection named "couchbase".
    /// <code lang="csharp">
    /// var builder = WebApplication.CreateBuilder(args);
    ///
    /// builder.AddCouchbaseClientBuilder("couchbase")
    ///        .WithKeyedHybridCache("service-key");
    /// </code>
    /// The created HybridCache service can then be resolved from an IServiceProvider:
    /// <code lang="csharp">
    /// IServiceProvider serviceProvider = builder.Services.BuildServiceProvider();
    ///
    /// var cache = serviceProvider.GetRequiredKeyedService&lt;HybridCache&gt;("service-key");
    /// </code>
    /// </example>
    public static AspireCouchbaseClientBuilder WithKeyedHybridCache(
        this AspireCouchbaseClientBuilder builder,
        string name,
        Action<CouchbaseCacheOptions>? configureDistributedCacheOptions = null,
        Action<HybridCacheOptions>? configureHybridCacheOptions = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(name);

        return WithHybridCacheCore(builder, name, configureDistributedCacheOptions, configureHybridCacheOptions);
    }

    /// <summary>
    /// Applies Couchbase-compatible default configuration to the <see cref="HybridCacheOptions"/>.
    /// </summary>
    /// <param name="options">The <see cref="HybridCacheOptions"/> to configure.</param>
    /// <remarks>
    /// - Sets <see cref="HybridCacheOptions.MaximumKeyLength"/> to the Couchbase maximum of 250 characters.
    /// - Sets <see cref="HybridCacheOptions.MaximumPayloadBytes"/> to the Couchbase maximum of 20MB.
    /// - Before .NET 11, sets <c>HybridCacheOptions.DisableCompression</c> to <c>true</c> to prefer Snappy compression built into the Couchbase SDK.
    /// </remarks>
    public static void ApplyCouchbaseDefaults(this HybridCacheOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.MaximumKeyLength = 250; // Maximum Couchbase key size
        options.MaximumPayloadBytes = 20 * 1024 * 1024; // Maximum 20MB Couchbase document size
#if !NET11_0_OR_GREATER
        // Prefer Snappy compression built into the Couchbase SDK. Obsolete in the .NET 11 HybridCache package, which
        // has no built-in compression to disable.
        options.DisableCompression = true;
#endif
    }

    private static AspireCouchbaseClientBuilder WithHybridCacheCore(
        this AspireCouchbaseClientBuilder builder,
        string? serviceKey,
        Action<CouchbaseCacheOptions>? configureDistributedCacheOptions = null,
        Action<HybridCacheOptions>? configureHybridCacheOptions = null)
    {
        void ConfigureHybridCacheOptions(HybridCacheOptions options)
        {
            options.ApplyCouchbaseDefaults();
            options.DistributedCacheServiceKey = serviceKey;

            configureHybridCacheOptions?.Invoke(options);
        }

        IHybridCacheBuilder cacheBuilder;
        if (serviceKey is null)
        {
            builder.WithDistributedCache(configureDistributedCacheOptions);

            cacheBuilder = builder.HostBuilder.Services.AddHybridCache(ConfigureHybridCacheOptions);
        }
        else
        {
            builder.WithKeyedDistributedCache(serviceKey, configureDistributedCacheOptions);

            cacheBuilder = builder.HostBuilder.Services.AddKeyedHybridCache(serviceKey, ConfigureHybridCacheOptions);
        }

        cacheBuilder.AddSerializerFactory<CouchbaseCacheSerializerFactory>();

        return builder;
    }
}
