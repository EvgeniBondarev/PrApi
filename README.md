# PrApi API для MNK

API предназначен для быстрого поиска товаров и получения связанных данных из БД `MNK` и `ST2`.

## Схема базы данных

![Схема базы данных MNK](PrApi/Docs/MNK%20-%20products.png)

## Основные возможности

- Поиск товаров по артикулу с нечетким сопоставлением.
- Опциональное уточнение по бренду.
- Два режима выдачи поиска:
  - быстрый (`includeDetails=false`, по умолчанию),
  - детальный (`includeDetails=true`).
- Получение полной карточки товара по `id`.
- Справочники: бренды, категории, атрибуты, OEM-коды.
- Кэширование результатов поиска и карточек товара.
- Отдельная ветка `api/ozon` для таблицы `ST2.Products`.

## Технологии

- ASP.NET Core Minimal API (`net8.0`)
- EF Core + Pomelo MySQL
- Swagger / OpenAPI
- In-memory cache (`IMemoryCache`)

## Базовый адрес

- Локально: `http://127.0.0.1:5088`
- Префиксы API:
  - `/api/mnk`
  - `/api/ozon`

## Swagger

- UI: `http://127.0.0.1:5088/swagger`

## Быстрый старт

1. Настрой строки подключения:
   - `ConnectionStrings:Mnk`
   - `ConnectionStrings:St2`
2. Собери и запусти проект:

```bash
dotnet build
dotnet run --project PrApi/PrApi.csproj --urls http://127.0.0.1:5088
```

## Docker (из коробки с боевыми БД)

Контейнер можно запускать без дополнительной настройки строк подключения.
В `Dockerfile` уже прописаны `ConnectionStrings__Mnk` и `ConnectionStrings__St2`.

### Сборка Linux-образа

```bash
docker buildx build --platform linux/amd64 -t bondarevevgeni/prapi:latest --load .
```

### Запуск контейнера

```bash
docker run -d --name prapi -p 5088:8080 bondarevevgeni/prapi:latest
```

Образ уже опубликован в Docker Hub:

- `bondarevevgeni/prapi:latest`

### Проверка

```bash
curl "http://127.0.0.1:5088/swagger/index.html"
curl "http://127.0.0.1:5088/api/mnk/products/search?article=02257&take=3"
curl "http://127.0.0.1:5088/api/ozon/products/search?article=1640020&take=3"
```

### Остановка и удаление

```bash
docker stop prapi
docker rm prapi
```

## Эндпоинты

## Ozon (ST2)

### 0) Поиск товаров ST2

`GET /api/ozon/products/search`

Поиск по `article`, `barcode` или общей строке `query`.

- `article` (string, опционально) — артикул (умный поиск, включая варианты записи).
- `barcode` (string, опционально) — штрихкод.
- `query` (string, опционально) — общая строка для поиска по артикулу/штрихкоду.
- `skip` (int, опционально, по умолчанию `0`) — смещение.
- `take` (int, опционально, по умолчанию `30`, максимум `100`) — размер страницы.

Важно:
- Нужно передать хотя бы один параметр из `article`, `barcode`, `query`.
- Поле `CurrentPriceWithDiscount` намеренно не возвращается.
- В ответе есть поле `cleanArticle` — часть артикула до знака `=`.

Пример:

```bash
curl "http://127.0.0.1:5088/api/ozon/products/search?article=1640020"
```

### 0.1) Карточка товара ST2 по ID

`GET /api/ozon/products/{id}`

Возвращает одну запись из `ST2.Products` без поля `CurrentPriceWithDiscount`.

Пример:

```bash
curl "http://127.0.0.1:5088/api/ozon/products/100"
```

### 1) Поиск товаров

`GET /api/mnk/products/search`

#### Параметры запроса

- `article` (string, обязательно) — артикул для поиска.
- `brand` (string, опционально) — бренд для дополнительного ранжирования.
- `skip` (int, опционально, по умолчанию `0`) — смещение.
- `take` (int, опционально, по умолчанию `30`, максимум `100`) — размер страницы.
- `includeDetails` (bool, опционально, по умолчанию `false`) — режим выдачи:
  - `false`: только `id`, `article`, `brand`,
  - `true`: полная карточка со связанными данными.

#### Примечания по поиску

- Сравнение нечувствительно к регистру.
- Для релевантности игнорируются спецсимволы в артикуле/бренде.
- Поддерживается нечеткое сопоставление (опечатки в бренде и вариации записи артикула).

#### Примеры

```bash
# Быстрый режим
curl "http://127.0.0.1:5088/api/mnk/products/search?article=02257"

# С уточнением бренда
curl "http://127.0.0.1:5088/api/mnk/products/search?article=02257&brand=frbi"

# Детальный режим
curl "http://127.0.0.1:5088/api/mnk/products/search?article=02257&includeDetails=true&take=20"
```

---

### 2) Карточка товара по ID

`GET /api/mnk/products/{id}`

- Возвращает полную карточку товара:
  - бренд,
  - категория,
  - атрибуты,
  - OEM-коды,
  - кроссы.

```bash
curl "http://127.0.0.1:5088/api/mnk/products/6"
```

---

### 3) Справочник брендов

`GET /api/mnk/brands`

- `q` (string, опционально) — фильтр по названию.
- `take` (int, опционально, по умолчанию `50`, максимум `200`).

```bash
curl "http://127.0.0.1:5088/api/mnk/brands?q=feb&take=20"
```

---

### 4) Справочник категорий

`GET /api/mnk/categories`

- `parentId` (long, опционально) — фильтр по родительской категории.
- `q` (string, опционально) — фильтр по названию.
- `take` (int, опционально, по умолчанию `50`, максимум `200`).

```bash
curl "http://127.0.0.1:5088/api/mnk/categories?parentId=8010&take=20"
```

---

### 5) Справочник атрибутов

`GET /api/mnk/attributes`

- `q` (string, опционально) — фильтр по названию.
- `take` (int, опционально, по умолчанию `50`, максимум `200`).

```bash
curl "http://127.0.0.1:5088/api/mnk/attributes?q=диаметр&take=20"
```

---

### 6) Справочник OEM-кодов

`GET /api/mnk/oem-codes`

- `q` (string, опционально) — фильтр по `code` и `mark`.
- `take` (int, опционально, по умолчанию `50`, максимум `200`).

```bash
curl "http://127.0.0.1:5088/api/mnk/oem-codes?q=3550350051&take=20"
```

## Формат ошибок

### Ошибка валидации (`400`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "take": ["Take must be greater than 0."]
  }
}
```

или:

```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Invalid request.",
  "status": 400,
  "detail": "Required parameter \"string article\" was not provided from query string."
}
```

### Внутренняя ошибка (`500`)

```json
{
  "type": "https://httpstatuses.com/500",
  "title": "Internal server error.",
  "status": 500,
  "detail": "Unexpected error occurred."
}
```

## Рекомендации по использованию

- Для списков всегда использовать быстрый режим: `includeDetails=false`.
- Полные данные запрашивать точечно через `GET /api/mnk/products/{id}`.
- Это снижает нагрузку на БД и дает более стабильное время ответа.

## Совместимость

- Целевая платформа: `net8.0`.
