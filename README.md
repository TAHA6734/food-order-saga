# Food Order Saga

Olay güdümlü mikroservis mimarisiyle online yemek sipariş sistemi. Öğrenme ve portföy projesi:
iş mantığı bilerek basit, dağıtık sistem kısımları (RabbitMQ, Saga, Outbox, Redis, YARP) asıl konu.

> Durum: **Aşama 2 – İlk event.** Sipariş `OrderCreated` yayınlıyor; Restaurant stoğu düşüp `ItemsReserved` / `ItemsUnavailable` yayınlıyor.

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

## API (Gateway üzerinden, http://localhost:8000)

| Metot | Yol | Açıklama |
|---|---|---|
| GET | `/restaurants` | Restoran listesi |
| GET | `/restaurants/{id}` | Restoran + menü (fiyat, stok) |
| POST | `/restaurants` | `{ "name": "..." }` |
| POST | `/restaurants/{id}/menu-items` | `{ "name", "price", "stock" }` |
| PUT / DELETE | `/restaurants/{id}/menu-items/{itemId}` | Ürün güncelle / sil |
| POST | `/orders` | `{ "restaurantId", "customerEmail", "lines": [{ "menuItemId", "quantity" }] }` → `202` + `orderId` |
| GET | `/orders/{id}` | Sipariş ve durumu |

Örnek:

```powershell
Invoke-RestMethod http://localhost:8000/restaurants
$body = '{"restaurantId":1,"customerEmail":"test@example.com","lines":[{"menuItemId":1,"quantity":2}]}'
$r = Invoke-RestMethod http://localhost:8000/orders -Method Post -ContentType application/json -Body $body
Invoke-RestMethod "http://localhost:8000/orders/$($r.orderId)"
```

## Event akışı (şimdiki hâli)

| Event | Yayınlayan | Dinleyen | Ne olur |
|---|---|---|---|
| `OrderCreated` | Order | Restaurant | Stok düşmeyi dener (hepsi ya da hiçbiri) |
| `ItemsReserved` | Restaurant | – (Aşama 3) | Stok ayrıldı, toplam tutar içinde |
| `ItemsUnavailable` | Restaurant | – (Aşama 3) | Stok yetersiz, hiçbir stok düşülmedi |

RabbitMQ'da görmek için http://localhost:15672 (kullanıcı/şifre `.env`'de):
- **Exchanges** sekmesi: `Contracts:OrderCreated`, `Contracts:ItemsReserved`, `Contracts:ItemsUnavailable`
- **Queues** sekmesi: `order-created` (Restaurant'ın kuyruğu, 1 consumer)

## Kararlar

- **MassTransit 8.x:** v9 ticari lisanslı. v8 Apache 2.0 kalıyor ama resmi bakımı 2026 sonunda bitiyor.
  Alternatifler: Wolverine (MIT), OpenTransit (v8 fork'u).
- **Tek Dockerfile:** tüm servisler aynı şekilde derleniyor; hangisi olduğunu `PROJECT` build argümanı seçiyor.
- **Servis başına DB kullanıcısı:** `docker/postgres/init.sh` her servise kendi kullanıcısını ve sadece ona ait DB'yi açar;
  başka servisin DB'sine bağlanmak `CONNECT privilege` hatası verir. Şifre değiştirince: `docker compose down -v`.
- **Sipariş toplamı Order'da hesaplanmıyor:** fiyatların sahibi Restaurant. Order servisi HTTP ile fiyat soramaz;
  toplam, stok ayrıldığında event ile gelecek (Aşama 2-3). O zamana kadar `totalAmount` boş.
- **Stok atomik düşer:** `UPDATE ... SET stock = stock - n WHERE stock >= n` tek SQL; aynı anda gelen siparişler
  stoğu eksiye düşüremez. Tüm satırlar tek transaction'da: biri yetmezse öncekiler de geri alınır.
- **Migration'lar açılışta uygulanıyor:** tek kopya için yeterli; çok kopyada ayrı bir adım olmalı.
- **Notification'ın da DB'si var:** MassTransit inbox'ı DB ister; yoksa aynı event iki mail gönderir.
- **Sipariş durumları:** Pending → ItemsReserved → Confirmed → Preparing → OnTheWay → Delivered / Cancelled
  (`Paid` ayrı durum değil; ödeme başarılı = Confirmed).
