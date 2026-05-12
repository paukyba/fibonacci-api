# Fibonacci API

A minimal, REST API built with **ASP.NET Core (.NET 10)** that returns the nth Fibonacci number.

---

## Table of Contents

- [How It Works](#how-it-works)
- [Running Locally](#running-locally)
- [API Reference](#api-reference)
- [Testing the API](#testing-the-api)
- [Running with Docker](#running-with-docker)
  - [Build the image](#build-the-image)
  - [Run the container](#run-the-container)
  - [Enabling Debug Logging](#enabling-debug-logging)
  - [Checking Prometheus Metrics](#checking-prometheus-metrics)
  - [Using Docker Compose](#using-docker-compose-optional)
  - [Deploying to Kubernetes](#deploying-to-kubernetes)
- [Production Deployment](#production-deployment)
  - [Containerisation](#containerisation)
  - [CI/CD](#cicd)
  - [Monitoring & Logging](#monitoring--logging)
  - [Scaling](#scaling)

---

## How It Works

| Concern | Decision |
|---|---|
| **Algorithm** | Iterative bottom-up — O(n) time, O(1) space, no stack overflow |
| **Compute strategy** | Two strategies selectable via config (Strategy Pattern): **Scratch** and **Checkpoint** (see below) |
| **Caching** | `ICacheService` abstraction backed by `IMemoryCache`. No TTL — Fibonacci values are deterministic and never change |
| **Large numbers** | `long` for n ≤ 92, `BigInteger` for n > 92 — no overflow at any input |
| **Validation** | FluentValidation — rejects n < 0 with a structured 400 response |
| **Swappable cache** | Switching to Redis requires changing **one line** in `Program.cs` (Strategy Pattern) |

### Compute Strategies

| Strategy | Config | How it works | Best for |
|---|---|---|---|
| **Scratch** (`ScratchComputeStrategy`) | `CheckpointCachingEnabled: false` | Iterates from F(0) to F(n) on every result-cache miss | Low n values or when memory usage must be minimised |
| **Checkpoint** (`CheckpointComputeStrategy`) | `CheckpointCachingEnabled: true` | Stores intermediate pairs `(F(k), F(k-1))` in cache at every `CheckpointStep` interval. On a result-cache miss, finds the nearest cached checkpoint below n and resumes iteration from there instead of from zero | Large or varied n values where re-computation from scratch would be expensive |

**Example — Checkpoint strategy with step 50:**

```
Request F(160):
  1. Result cache miss → delegate to CheckpointComputeStrategy
  2. Probe cache: F(150) hit → resume from F(150), F(149)
  3. Iterate 10 steps to reach F(160)
  4. Store checkpoint pairs along the way, store F(160) in result cache

Request F(60):
  1. Result cache miss → delegate to CheckpointComputeStrategy
  2. Probe cache: F(50) hit → resume from F(50), F(49)
  3. Iterate 10 steps to reach F(60)
```

---

## Running Locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Steps

```powershell
# Clone the repository
git clone https://github.com/paukyba/fibonacci-api.git
cd fibonacci-api/FibonacciApi

# Restore dependencies and run
dotnet run --project FibonacciApi/FibonacciApi.csproj
```

The API starts on `https://localhost:5001` and `http://localhost:5000` by default.

Swagger UI is available at: **http://localhost:5000**

---

## API Reference

### `GET /fibonacci`

Returns the nth Fibonacci number as a plain string.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `n` | integer | ✅ | Non-negative index into the Fibonacci sequence |

**Responses**

| Status | Description |
|---|---|
| `200 OK` | Plain string containing F(n) |
| `400 Bad Request` | Validation error — n is negative or not an integer |

---

## Testing the API

### Using curl

```powershell
# F(0) = 0
curl "http://localhost:5000/fibonacci?n=0"

# F(1) = 1
curl "http://localhost:5000/fibonacci?n=1"

# F(2) = 1
curl "http://localhost:5000/fibonacci?n=2"

# F(10) = 55
curl "http://localhost:5000/fibonacci?n=10"

# Large input — BigInteger kicks in for n > 93
curl "http://localhost:5000/fibonacci?n=100"

# Invalid input — returns 400
curl "http://localhost:5000/fibonacci?n=-1"
```

### Using Swagger UI

Open **http://localhost:5000** in a browser, expand the `GET /fibonacci` endpoint, click **Try it out**, enter a value for `n`, and click **Execute**.

### Expected outputs

| n | F(n) |
|---|---|
| 0 | 0 |
| 1 | 1 |
| 2 | 1 |
| 10 | 55 |
| 92 | 7540113804746346429 |
| 100 | 354224848179261915075 |

---

## Running with Docker

### Build the image

```powershell
# Default build — uses values from appsettings.json baked in as image defaults
docker build -t fibonacci-api .
```

Override checkpoint settings **at build time** using `--build-arg`.
These values are baked into the image as `ENV` defaults and apply unless overridden at runtime:

```powershell
# Disable checkpoint caching
docker build --build-arg CHECKPOINT_ENABLED=false -t fibonacci-api .

# Custom step size
docker build --build-arg CHECKPOINT_STEP=100 -t fibonacci-api .

# Both together
docker build --build-arg CHECKPOINT_ENABLED=true --build-arg CHECKPOINT_STEP=200 -t fibonacci-api .
```

---

### Run the container

```powershell
# Default — uses whatever was baked into the image at build time
docker run -p 5050:8080 fibonacci-api
```

Override checkpoint settings **at runtime** using `-e`.
Runtime env vars always win over the baked-in `ENV` defaults:

```powershell
# Disable checkpoint caching at runtime
docker run -p 5050:8080 -e Fibonacci__CheckpointCachingEnabled=false fibonacci-api

# Change step size at runtime
docker run -p 5050:8080 -e Fibonacci__CheckpointStep=100 fibonacci-api

# Both together
docker run -p 5050:8080 -e Fibonacci__CheckpointCachingEnabled=true -e Fibonacci__CheckpointStep=200 fibonacci-api
```

> **Note:** ASP.NET Core uses `__` (double underscore) as the section separator in environment variable names.
> `Fibonacci__CheckpointCachingEnabled` maps to `Fibonacci:CheckpointCachingEnabled` in `appsettings.json`.

The API is now available at **http://localhost:8080**.

---

### Enabling Debug Logging

By default the log level is `Information`. To see `Debug` log lines (cache hits, misses, checkpoint decisions) pass the log level override as an environment variable:

```powershell
# Docker — enable Debug logging at runtime
docker run -p 5050:8080 -e Logging__LogLevel__Default=Debug fibonacci-api

# Combined with checkpoint settings
docker run -p 5050:8080 `
  -e Logging__LogLevel__Default=Debug `
  -e Fibonacci__CheckpointCachingEnabled=true `
  -e Fibonacci__CheckpointStep=50 `
  fibonacci-api
```

In Kubernetes, add to the pod `env:` or ConfigMap:

```yaml
env:
  - name: Logging__LogLevel__Default
    value: "Debug"
```

> **Tip:** To reduce noise, target only the Fibonacci service instead of all loggers:
> ```powershell
> -e Logging__LogLevel__FibonacciApi.Services.FibonacciService=Debug
> ```
> This keeps ASP.NET Core framework logs at `Information` while showing full Debug output from the service.

---

### Checking Prometheus Metrics

When the container is running, Prometheus metrics are exposed at **http://localhost:8080/metrics**.

```powershell
# View raw metrics output in the terminal
curl http://localhost:5050/metrics

# Filter to Fibonacci-specific metrics only
curl -s http://localhost:5050/metrics | Select-String fibonacci_
```

**Example output:**

```
# HELP fibonacci_cache_result_hits_total Number of requests served from the result cache (F(n) already computed).
# TYPE fibonacci_cache_result_hits_total counter
fibonacci_cache_result_hits_total 42

# HELP fibonacci_cache_result_misses_total Number of requests that required computation (result cache miss).
# TYPE fibonacci_cache_result_misses_total counter
fibonacci_cache_result_misses_total 8

# HELP fibonacci_checkpoint_hits_total Number of computations that resumed from a cached checkpoint.
# TYPE fibonacci_checkpoint_hits_total counter
fibonacci_checkpoint_hits_total 5

# HELP fibonacci_checkpoint_misses_total Number of computations that started from zero (no checkpoint available).
# TYPE fibonacci_checkpoint_misses_total counter
fibonacci_checkpoint_misses_total 3

# HELP fibonacci_computation_duration_seconds Time spent computing F(n), excluding result-cache hits.
# TYPE fibonacci_computation_duration_seconds histogram
fibonacci_computation_duration_seconds_bucket{le="0.0001"} 6
fibonacci_computation_duration_seconds_bucket{le="0.001"} 8
fibonacci_computation_duration_seconds_sum 0.003241
fibonacci_computation_duration_seconds_count 8
```

**Calculating cache hit ratio from the counters:**

```
hit ratio = hits / (hits + misses)
          = fibonacci_cache_result_hits_total / (fibonacci_cache_result_hits_total + fibonacci_cache_result_misses_total)
```

**HTTP request metrics** (provided automatically by `prometheus-net`) are also available:

```powershell
# Filter HTTP metrics
curl -s http://localhost:5050/metrics | Select-String http_
```

---

### Using Docker Compose (optional)

```yaml
# docker-compose.yml
services:
  fibonacci-api:
    build: .
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - Fibonacci__CheckpointCachingEnabled=true
      - Fibonacci__CheckpointStep=50
```

```powershell
docker compose up
```

---

### Deploying to Kubernetes

Pass the settings via `env:` directly in the pod spec, or source them from a `ConfigMap`.

#### Inline env vars in pod spec

```yaml
containers:
  - name: fibonacci-api
    image: fibonacci-api:latest
    ports:
      - containerPort: 8080
    env:
      - name: Fibonacci__CheckpointCachingEnabled
        value: "true"
      - name: Fibonacci__CheckpointStep
        value: "50"
```

#### Using a ConfigMap

```yaml
# configmap.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: fibonacci-config
data:
  Fibonacci__CheckpointCachingEnabled: "true"
  Fibonacci__CheckpointStep: "50"
```

```powershell
kubectl apply -f configmap.yaml
```

Reference the ConfigMap in the pod spec:

```yaml
containers:
  - name: fibonacci-api
    image: fibonacci-api:latest
    ports:
      - containerPort: 8080
    envFrom:
      - configMapRef:
          name: fibonacci-config
```

---

### Configuration priority (highest to lowest)

| Source | How to set |
|---|---|
| Kubernetes `env:` / `envFrom:` | Pod spec or ConfigMap |
| Docker `-e` flag | `docker run -e Fibonacci__CheckpointStep=100` |
| `ENV` baked into image | `docker build --build-arg CHECKPOINT_STEP=100` |
| `appsettings.json` | Defaults committed to the repository |
---

## Production Deployment

### Containerisation

The included multi-stage `Dockerfile` produces a minimal runtime image:

- **Stage 1 (build):** Uses the full .NET SDK to restore and publish.
- **Stage 2 (runtime):** Copies only the published output into a lightweight ASP.NET runtime image (~100 MB vs ~700 MB for the SDK image).

This reduces the attack surface and speeds up deployments. The image can be pushed to any OCI-compliant registry:

- **GitHub Container Registry (GHCR)**
- **Azure Container Registry (ACR)**
- **Docker Hub**

From there it can be deployed to **Azure Container Apps**, **AKS**, **App Service (Linux)**, or any Kubernetes cluster.

---

### Kubernetes CI/CD

Steps to set up a full CI/CD pipeline that builds, pushes, and deploys to a Kubernetes cluster:

1. **Create a container registry** (e.g. Azure Container Registry, GHCR, or Docker Hub) and note the registry URL.

2. **Add GitHub Actions secrets** in the repository settings:
   - `REGISTRY_USERNAME` — registry login username
   - `REGISTRY_PASSWORD` — registry login password or token
   - `KUBE_CONFIG` — base64-encoded `~/.kube/config` with credentials for the target cluster

3. **Write Kubernetes manifests** and commit them to the repository (e.g. `k8s/deployment.yaml`, `k8s/service.yaml`):
   - `Deployment` — references the image with a tag placeholder (`image: <registry>/fibonacci-api:$IMAGE_TAG`)
   - `Service` — exposes the deployment (ClusterIP for internal, LoadBalancer/Ingress for external traffic)
   - `ConfigMap` — holds `Fibonacci__CheckpointCachingEnabled` and `Fibonacci__CheckpointStep` values

4. **Extend the CI workflow** (`ci.yml`) with a deploy job that runs only on pushes to `main`:
   1. Log in to the container registry.
   2. Build and push the Docker image tagged with the Git SHA (`${{ github.sha }}`).
   3. Install `kubectl` and write `KUBE_CONFIG` to `~/.kube/config`.
   4. Replace the image tag placeholder in the deployment manifest (`sed` or `envsubst`).
   5. Run `kubectl apply -f k8s/` to apply all manifests.
   6. Run `kubectl rollout status deployment/fibonacci-api` to confirm the rollout succeeds.

5. **Verify the deployment**:
   ```powershell
   kubectl get pods
   kubectl get service fibonacci-api
   curl http://<EXTERNAL-IP>/fibonacci?n=10
   ```

6. **Optional hardening steps**:
   - Add a `readinessProbe` and `livenessProbe` on `GET /fibonacci?n=1` so Kubernetes only routes traffic to healthy pods.
   - Set `resources.requests` and `resources.limits` (CPU/memory) on the container.
   - Add a `HorizontalPodAutoscaler` targeting CPU utilisation to scale replicas automatically.
   - Store sensitive values (registry credentials, external config) in Kubernetes `Secret` objects instead of `ConfigMap`.

---

### Monitoring & Logging

**Structured logging** is built into ASP.NET Core. In production, route logs to a centralised sink:

| Tool | How |
|---|---|
| **Azure Monitor / Application Insights** | Add `Microsoft.ApplicationInsights.AspNetCore`, call `AddApplicationInsightsTelemetry()` |
| **Seq / ELK** | Add Serilog with the relevant sink |
| **Prometheus + Grafana** | Add `prometheus-net.AspNetCore`, scrape `/metrics` |

Recommended metrics to track:

- Request rate and latency (`/fibonacci` endpoint)
- Cache hit ratio (add a counter in `MemoryCacheService`)
- Error rate (4xx/5xx)
- Memory usage (relevant because the in-memory cache grows with unique n values)

---

### Scaling

#### Horizontal scaling (stateless API tier)

The API itself is **stateless** — all mutable state is in the cache. Multiple instances can run behind a load balancer with no coordination needed.

#### Cache considerations at scale

| Scenario | Solution |
|---|---|
| Single instance | `IMemoryCache` (current implementation) |
| Multiple instances, warm cache wanted | Replace `MemoryCacheService` with `RedisCacheService` — one line change in `Program.cs` |
| Very high read throughput | Redis cluster with read replicas |

Switching to Redis:

```csharp
// Program.cs — replace this one line:
builder.Services.AddSingleton<ICacheService, MemoryCacheService>();
// with:
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
```

#### Platform options

| Platform | Notes |
|---|---|
| **Azure Container Apps** | Serverless containers, built-in autoscaling on HTTP traffic, KEDA support |
| **AKS** | Full Kubernetes — HorizontalPodAutoscaler on CPU/RPS metrics |
| **Azure App Service** | Simple, managed — scale out via auto-scale rules |

For most workloads, **Azure Container Apps** gives the best balance of simplicity and scalability for a stateless HTTP API like this one.
