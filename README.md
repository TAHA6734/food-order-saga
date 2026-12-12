# Food Order Saga

Olay güdümlü mikroservis mimarisiyle online yemek sipariş sistemi. Öğrenme ve portföy projesi:
iş mantığı bilerek basit, dağıtık sistem kısımları (RabbitMQ, Saga, Outbox, Redis, YARP) asıl konu.

> Durum: **Aşama 0 – İskelet.** Servisler ayağa kalkıyor, henüz iş mantığı yok.

## Servisler

| Servis | Port (host) | Görev |
|---|---|---|
| Gateway (YARP) | 8000 | Tek giriş noktası: `/restaurants/**`, `/orders/**` |
| Restaurant.Api | 5001 | Restoran, menü, porsiyon stoğu |
| Order.Api | 5002 | Sipariş ve durum takibi |
| Payment.Api | 5003 | Sahte ödeme |
| Notification.Api | 5004 | Mailpit'e mail |
| Contracts | – | Sadece event/mesaj record'ları |

Altyapı: PostgreSQL (servis başına ayrı DB), RabbitMQ (UI: http://localhost:15672),
Redis, Mailpit (UI: http://localhost:8025).

## Çalıştırma

```powershell
Copy-Item .env.example .env
docker compose up --build -d --wait
docker compose ps
```

Hepsi `healthy` görünmeli. Tek tek kontrol: `Invoke-WebRequest http://localhost:8000/health`.

Durdurmak: `docker compose down` (veritabanını da silmek için `docker compose down -v`).

## Kararlar

- **MassTransit 8.x:** v9 ticari lisanslı. v8 Apache 2.0 kalıyor ama resmi bakımı 2026 sonunda bitiyor.
  Alternatifler: Wolverine (MIT), OpenTransit (v8 fork'u).
- **Tek Dockerfile:** tüm servisler aynı şekilde derleniyor; hangisi olduğunu `PROJECT` build argümanı seçiyor.
- **Notification'ın da DB'si var:** MassTransit inbox'ı DB ister; yoksa aynı event iki mail gönderir.
- **Sipariş durumları:** Pending → ItemsReserved → Confirmed → Preparing → OnTheWay → Delivered / Cancelled
  (`Paid` ayrı durum değil; ödeme başarılı = Confirmed).
