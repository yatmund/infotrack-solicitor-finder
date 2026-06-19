var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 + the pgvector extension (for semantic search), with a persistent data
// volume and pgAdmin for inspection.
// Note: PG18 moved PGDATA to a version-specific subdir (/var/lib/postgresql/18/docker), so the
// volume must mount at /var/lib/postgresql (not the old .WithDataVolume() target
// /var/lib/postgresql/data, which PG18 rejects). See dotnet/aspire#13792.
var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18")
    .WithVolume("solicitors-pgdata", "/var/lib/postgresql")
    .WithPgAdmin();

var solicitorsDb = postgres.AddDatabase("solicitors");

// Prometheus + Grafana for persistent metrics dashboards, alongside the Aspire dashboard.
// Prometheus scrapes the API's /metrics endpoint (fixed host port 9464); Grafana reads Prometheus.
var prometheus = builder.AddContainer("prometheus", "prom/prometheus", "v3.2.1")
    .WithBindMount("prometheus", "/etc/prometheus", isReadOnly: true)
    .WithArgs("--config.file=/etc/prometheus/prometheus.yml")
    .WithHttpEndpoint(targetPort: 9090, name: "http");

var grafana = builder.AddContainer("grafana", "grafana/grafana")
    .WithBindMount("grafana/config", "/etc/grafana", isReadOnly: true)
    .WithBindMount("grafana/dashboards", "/var/lib/grafana/dashboards", isReadOnly: true)
    .WithEnvironment("PROMETHEUS_ENDPOINT", prometheus.GetEndpoint("http"))
    .WithHttpEndpoint(targetPort: 3000, name: "http");

// Toggle for the local semantic-search feature (default "true" in appsettings.json under
// Parameters:enable-semantic-search). Override at runtime, e.g.
// Parameters__enable-semantic-search=false   or   --Parameters:enable-semantic-search false
var enableSemanticSearch = builder.AddParameter("enable-semantic-search");

// Optional outbound webhook for new-solicitor alerts (Slack / Discord / generic incoming webhook).
// Defaults to empty so a fresh clone starts with no configuration (the notifier simply no-ops until
// a URL is set). To enable, put the real URL in the AppHost's user-secrets — never appsettings — e.g.
// dotnet user-secrets set "Parameters:notifications-webhook-url" "https://hooks.slack.com/services/…"
// We resolve the value ourselves (config first, empty fallback) so the secret parameter is never
// "unresolved" — an unresolved required parameter would block the api (and the frontend waiting on it).
var webhookUrl = builder.AddParameter(
    "notifications-webhook-url",
    () => builder.Configuration["Parameters:notifications-webhook-url"] ?? string.Empty,
    secret: true);

// Backend API: depends on the database and waits for it to be ready.
var api = builder.AddProject<Projects.InfoTrack_Api>("api")
    .WithReference(solicitorsDb)
    .WaitFor(solicitorsDb)
    .WithEnvironment("SemanticSearch__Enabled", enableSemanticSearch)
    .WithEnvironment("Notifications__Webhook__Url", webhookUrl)
    // Fixed host port so Prometheus can scrape /metrics at a stable address (host.docker.internal:9464).
    .WithHttpEndpoint(port: 9464, name: "metrics");

// React/TypeScript SPA, served by Vite. The API base URL is injected for the browser build.
// WithNpm() runs an `npm ci` install step before the dev script, so a fresh clone works with
// just `dotnet run` on the AppHost — no manual `npm install` needed.
builder.AddViteApp("frontend", "../../frontend")
    .WithNpm()
    .WithRunScript("dev")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    .WithExternalHttpEndpoints();

builder.Build().Run();
