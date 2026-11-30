# Integration Events Contract: G2/G3 → G4

## Contract ownership and boundary

G4 owns this consumer contract. G2 emits `evento.cambiado`; G3 emits
`cuota.vence`; G4 consumes both and creates G4-owned notices. G4 does not call
G2/G3 read APIs, query their storage, or expand recipient groups.

The schema is transport-neutral. The project still needs to select the
delivery transport, authentication between producers and consumer, retry and
poison-message policies, ordering guarantees, and retention. Those choices
must not alter the event semantics below.

## Versioning

This document proposes the initial event schema **v1.0**. It is a draft, not an
approved producer contract: G2/G3 must confirm their payloads before real
integration. In particular, the Constitution lists `cuota.vence {userId,
fecha}`; adding `eventId` is proposed to satisfy idempotency and requires G3
approval. The event name and schema version are contract metadata and must be
carried or otherwise unambiguously identified by the selected transport.
Additive optional fields may be introduced compatibly within the v1 major
version. Removing or changing the meaning of a field requires a new major
schema version and a migration and compatibility period agreed by producers
and consumer.

## Common requirements

- `eventId` is an opaque, producer-generated logical identity. The same logical
  event must retain the same `eventId` across redelivery.
- `eventId` must be unique within its producer and event type.
- Timestamps, when added to a later compatible schema, use ISO 8601 with a
  timezone. Identifiers remain opaque.
- Events contain only information needed to create the notice. They must not
  contain diagnoses, health details, or unrelated personal data.
- G4 accepts only events with valid required fields and explicit recipients.
  It never substitutes a broader audience when an event is malformed.

## `evento.cambiado` — G2 producer

G2 provides recipients already calculated by G2 from the affected event's
membership. G4 does not calculate or look up membership.

```json
{
  "eventId": "evt-g2-opaque-001",
  "destinatarios": ["usr-123", "usr-456"],
  "texto": "La actividad del sábado cambia de horario."
}
```

| Field | Type | Required | Rule |
|---|---|---:|---|
| `eventId` | string | Yes | Stable opaque identity for deduplication |
| `destinatarios` | array of strings | Yes | Explicit `userId` recipients calculated by G2 |
| `texto` | string | Yes | Notice text supplied by G2 |

G4 maps recipients to `Aviso.userIdsDestino`, sets `origen=evento_g2` and
`tipo=actividad`, and stores the event identity in `claveIdempotencia`.

## `cuota.vence` — G3 producer

G3 identifies the recipient directly. G4 does not query G3 to enrich the event.
When the member is a minor, G3 resolves the responsible adult/tutor and puts the
tutor's `userId` directly in the event (minors do not manage payments). G3
decides the emission timing and frequency prior to due date. The stable
`eventId` is required to meet FR-022's idempotency requirement. G3 and G4 agree
on a joint idempotency test where a redelivered synthetic `cuota.vence` creates
exactly one notice in G4.

```json
{
  "eventId": "evt-g3-opaque-001",
  "userId": "usr-123",
  "fecha": "2026-12-01T00:00:00+01:00"
}
```

| Field | Type | Required | Rule |
|---|---|---:|---|
| `eventId` | string | Yes | Stable opaque identity for deduplication; confirmation by G3 is an integration gate |
| `userId` | string | Yes | Explicit notice recipient |
| `fecha` | datetime string | Yes | ISO 8601 with timezone |

G4 maps `userId` to the sole `Aviso.userIdsDestino` entry, sets
`origen=evento_g3` and `tipo=cuota_vence`, and stores the event identity in
`claveIdempotencia`.

## Idempotent processing

G4 enforces uniqueness for `(origen, eventId)` and commits that key with the
created `Aviso` in one local transaction. A redelivery with the same key and
same payload creates no second notice. Reuse of a key with a different payload
is a contract violation; G4 must report it through the selected operational
error mechanism rather than silently overwrite the existing notice.

This contract requires idempotent effects; it does not promise exactly-once
delivery. Broker-specific deduplication may supplement but cannot replace
G4's durable uniqueness check.

## Open integration gates

- Confirm `eventId` field in `cuota.vence` and final transport (HTTP / Azure Service Bus / simulated for Phase A).
- The project agrees on notice title and priority mapping because the current
  event payloads do not provide those fields. G4 must not invent priority or
  message content.
