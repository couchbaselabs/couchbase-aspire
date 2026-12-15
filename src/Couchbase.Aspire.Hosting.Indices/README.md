# Couchbase.Aspire.Hosting.Indices library

Provides extension methods and resource definitions to add index management to a Couchbase cluster resource in an Aspire AppHost.

## Getting Started

### Prerequisites

- Aspire 17.0.1 or later, with an AppHost that targets .NET 10 or later. Any direct `Aspire.Hosting` or `Aspire.Hosting.AppHost` reference must be 17.0.1 or later.

### Install the package

```dotnetcli
dotnet add package Couchbase.Aspire.Hosting.Indices
```

The examples below add your service with `AddDotnetProject`, which comes from the `Aspire.Hosting.Dotnet` package:

```dotnetcli
dotnet add package Aspire.Hosting.Dotnet
```

## Usage example

In the _AppHost.cs_ file of your `AppHost`, add indices to a Couchbase bucket resource using the following methods:

```csharp
var couchbase = builder.AddCouchbase("couchbase");
var bucket = couchbase.AddBucket("mybucket")
    .WithIndices("../indices");

var myService = builder.AddDotnetProject("myservice", "../MyService/MyService.csproj")
    .WithReference(bucket)
    .WaitFor(bucket);
```

### Waiting for indices to be ready

It is also possible to wait for the indices to be applied before starting your application:

```csharp
var couchbase = builder.AddCouchbase("couchbase");
var bucket = couchbase.AddBucket("mybucket");

var bucketIndices = bucket.AddIndexManager("mybucket-indices")
    .WithIndices("../indices");

var myService = builder.AddDotnetProject("myservice", "../MyService/MyService.csproj")
    .WithReference(bucket)
    .WaitFor(bucket)
    .WaitForCompletion(bucketIndices);
```

## Index definition files

Index definition files are JSON or YAML files that define the indexes to be created on a Couchbase bucket. They may be referenced by directory
or by individual file. See [couchbase-index-manager Documentation](https://github.com/brantburnett/couchbase-index-manager/tree/main/packages/couchbase-index-manager-cli#definition-files) for details on the file format.

## Using with a secure Couchbase cluster

If your Couchbase cluster uses TLS/SSL, you may need to configure the index manager to trust the cluster's certificate.

```csharp
var certAuthorityCollection = builder.AddCertificateAuthorityCollection("couchbase-cert-authority")
    .WithCertificate(certificateWithPrivateKey);

var couchbase = builder.AddCouchbase("couchbase");
var bucket = couchbase.AddBucket("mybucket")
    .WithRootCertificateAuthority(certAuthorityCollection); // Use the certificate for the Couchbase cluster

var bucketIndices = bucket.AddIndexManager("mybucket-indices")
    .WithIndices("../indices")
    .WithCertificateAuthorityCollection(certAuthorityCollection); // Trust the certificate for index management

var myService = builder.AddDotnetProject("myservice", "../MyService/MyService.csproj")
    .WithReference(bucket)
    .WaitFor(bucket)
    .WaitForCompletion(bucketIndices);
```

## Feedback & contributing

https://github.com/couchbaselabs/couchbase-aspire
