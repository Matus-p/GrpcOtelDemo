# GrpcOtelDemo

This repository demonstrates a bug in ASP.NET Core gRPC OpenTelemetry instrumentation:

> **When a gRPC request is received with an invalid or empty `tracestate` header, the exported span is missing the `grpc.method` tag.**

A valid incoming request (with a well-formed W3C `traceparent`/`tracestate` or no propagation headers at all) produces a fully-annotated span that includes `grpc.method`. However, when the client sends a malformed or empty `tracestate` value, the instrumentation fails to populate the tag, making it impossible to filter or group traces by gRPC method in your observability backend.

---

## Span Examples

### ✅ Good span — `grpc.method` present

```
Activity.TraceId:            044cb087da7618104339f883c65fdcda
Activity.SpanId:             ce2a8bb6803a7927
Activity.TraceFlags:         Recorded
Activity.ParentSpanId:       571ef33ea8b120fa
Activity.DisplayName:        POST /greet.Greeter/SayHello
Activity.Kind:               Server
Activity.StartTime:          2026-06-11T12:33:27.3427681Z
Activity.Duration:           00:00:00.0063608
Activity.Tags:
    server.address: 172.19.160.1
    server.port: 54100
    http.request.method: POST
    url.scheme: http
    url.path: /greet.Greeter/SayHello
    network.protocol.version: 2
    user_agent.original: grpcurl/dev-build (no version set) grpc-go/1.61.0
    grpc.method: /greet.Greeter/SayHello    ← present ✅
    grpc.status_code: 0                     ← present ✅
    http.route: /greet.Greeter/SayHello
    http.response.status_code: 200
Instrumentation scope (ActivitySource):
    Name: Microsoft.AspNetCore
Resource associated with Activity:
    telemetry.sdk.name: opentelemetry
    telemetry.sdk.language: dotnet
    telemetry.sdk.version: 1.16.0
    service.name: unknown_service:GrpcOtelDemo
```

### ❌ Bad span — `grpc.method` missing

```
Activity.TraceId:            044cb087da7618104339f883c65fdcda
Activity.SpanId:             6034c520da7084d6
Activity.TraceFlags:         Recorded
Activity.ParentSpanId:       571ef33ea8b120fa
Activity.DisplayName:        POST /greet.Greeter/SayHello
Activity.Kind:               Server
Activity.StartTime:          2026-06-11T12:34:18.5193342Z
Activity.Duration:           00:00:00.0092857
Activity.Tags:
    server.address: 172.19.160.1
    server.port: 54100
    http.request.method: POST
    url.scheme: http
    url.path: /greet.Greeter/SayHello
    network.protocol.version: 2
    user_agent.original: grpcurl/dev-build (no version set) grpc-go/1.61.0
    http.route: /greet.Greeter/SayHello
    http.response.status_code: 200
Instrumentation scope (ActivitySource):
    Name: Microsoft.AspNetCore
Resource associated with Activity:
    telemetry.sdk.name: opentelemetry
    telemetry.sdk.language: dotnet
    telemetry.sdk.version: 1.16.0
    service.name: unknown_service:GrpcOtelDemo
	# grpc.method is ABSENT  ← bug ❌
```

---

## Reproducing with grpcurl

Start the server:

```powershell
dotnet run
```

The server listens on `http://0.0.0.0:54100` (HTTP/2, plain-text).

### ✅ Good request — no propagation headers (span has `grpc.method`)

```bash
grpcurl -plaintext \
  -d '{}' \
  -import-path ./Protos \
  -proto hello.proto \
  localhost:54100 \
  greet.Greeter/SayHello
```

### ✅ Good request — valid `traceparent` header, no `tracestate`

```bash
grpcurl -plaintext \
  -H 'traceparent: 00-044cb087da7618104339f883c65fdcda-571ef33ea8b120fa-01' \
  -d '{}' \
  -import-path ./Protos \
  -proto hello.proto \
  localhost:54100 \
  greet.Greeter/SayHello
```

### ❌ Bad request — empty `tracestate` header (`grpc.method` missing from span)

```bash
grpcurl -plaintext \
  -H 'traceparent: 00-044cb087da7618104339f883c65fdcda-571ef33ea8b120fa-01' \
  -H 'tracestate:' \
  -d '{}' \
  -import-path ./Protos \
  -proto hello.proto \
  localhost:54100 \
  greet.Greeter/SayHello
```

### ❌ Bad request — invalid `tracestate` value (`grpc.method` missing from span)

```bash
grpcurl -plaintext \
  -H 'traceparent: 00-044cb087da7618104339f883c65fdcda-571ef33ea8b120fa-01' \
  -H 'tracestate: invalid' \
  -d '{}' \
  -import-path ./Protos \
  -proto hello.proto \
  localhost:54100 \
  greet.Greeter/SayHello
```

---

## Project Structure

| File | Description |
|------|-------------|
| `Program.cs` | Minimal API host — wires up gRPC, OpenTelemetry tracing with console exporter |
| `Services/GreeterService.cs` | gRPC service implementation |
| `Protos/hello.proto` | Service contract (`Greeter.SayHello`) |
