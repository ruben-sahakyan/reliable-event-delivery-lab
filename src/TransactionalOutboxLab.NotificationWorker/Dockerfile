FROM mcr.microsoft.com/dotnet/sdk:8.0@sha256:1b955f179b02df4f0eb5fadedaa898cbe44d620a64aab52eec72c8e91d1355b5 AS build

WORKDIR /src

COPY TransactionalOutboxLab.NotificationWorker.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0.34@sha256:21b0f8ba67bef2f121781d17a8e21956aeaa2d8da8e4b5db0da1ea8f91e2b6a1 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "TransactionalOutboxLab.NotificationWorker.dll"]