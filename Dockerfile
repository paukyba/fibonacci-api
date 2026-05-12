# ─── Stage 1: Build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project file and restore dependencies first.
COPY FibonacciApi/FibonacciApi.csproj FibonacciApi/
RUN dotnet restore FibonacciApi/FibonacciApi.csproj

# Copy the rest of the source code and publish in Release mode.
COPY FibonacciApi/ FibonacciApi/
RUN dotnet publish FibonacciApi/FibonacciApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ─── Stage 2: Runtime ─────────────────────────────────────────────────────────
# Use the lightweight ASP.NET runtime image (no SDK tooling).
# This keeps the final image small and reduces the attack surface.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ARG CHECKPOINT_ENABLED=true
ARG CHECKPOINT_STEP=50
ENV Fibonacci__CheckpointCachingEnabled=$CHECKPOINT_ENABLED
ENV Fibonacci__CheckpointStep=$CHECKPOINT_STEP

# Copy only the published output from the build stage
COPY --from=build /app/publish .

# Expose port 8080 (ASP.NET Core default in .NET 8+ containers)
EXPOSE 8080

# Set the entry point
ENTRYPOINT ["dotnet", "FibonacciApi.dll"]
