#!/bin/sh
# Postgres ilk kez başlarken (boş volume) bir kez çalışır.
# Her servise kendi kullanıcısı + sadece ona ait veritabanı: servisler birbirinin DB'sine bağlanamaz.
set -e

create_service_db() {
  psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d postgres <<SQL
CREATE USER $1 PASSWORD '$2';
CREATE DATABASE ${1}_db OWNER $1;
REVOKE ALL ON DATABASE ${1}_db FROM PUBLIC;
SQL
}

# "order" SQL'de ayrılmış kelime, bu yüzden kullanıcı adı "orders".
create_service_db restaurant "$RESTAURANT_DB_PASSWORD"
create_service_db orders "$ORDER_DB_PASSWORD"
create_service_db payment "$PAYMENT_DB_PASSWORD"
create_service_db notification "$NOTIFICATION_DB_PASSWORD"
