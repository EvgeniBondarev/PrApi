Ниже представлено описание всех таблиц схемы `MNK`, их полей, связей и документация на основе предоставленного SQL-кода и изображения.

## 1. Общая структура

Схема предназначена для хранения информации о товарах (`products`), их брендах (`brands`), категориях поставщиков (`vendor_categories`), атрибутах (`product_attributes`), OEM-кодах (`product_oem`) и кросс-заменах (`product_crosses`).

---

## 2. Таблица `brands`

**Назначение:** Справочник брендов/производителей.

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `id` | bigint | NO | Первичный ключ, автоинкремент |
| `name` | varchar(255) | NO | Название бренда (уникальное) |
| `jc_id` | int | YES | Внешний идентификатор (например, из 1С или JC) |
| `td_id` | int | YES | Внешний идентификатор (например, из TD) |

**Индексы:** `PRIMARY KEY (id)`, `UNIQUE KEY uk_name (name)`

---

## 3. Таблица `vendor_categories`

**Назначение:** Иерархический справочник категорий товаров со стороны поставщика.

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `id` | bigint | NO | Первичный ключ, автоинкремент |
| `name` | varchar(255) | NO | Название категории (уникальное) |
| `vendor_code` | varchar(255) | NO | Код категории у поставщика |
| `parent_id` | bigint | YES | Ссылка на родительскую категорию (самореференция) |

**Индексы:** `PRIMARY KEY (id)`, `UNIQUE KEY uk_name (name)`, `KEY idx_parent (parent_id)`  
**Связи:** `CONSTRAINT fk_vc_parent FOREIGN KEY (parent_id) REFERENCES vendor_categories (id) ON DELETE SET NULL ON UPDATE CASCADE`

---

## 4. Таблица `products`

**Назначение:** Основная таблица товаров (оригиналов и аналогов).

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `id` | bigint | NO | Первичный ключ, автоинкремент |
| `article` | varchar(255) | NO | Артикул товара |
| `brand_id` | bigint | NO | Ссылка на бренд |
| `vendor_code` | varchar(255) | NO | Код товара у поставщика |
| `vendor_category_id` | bigint | YES | Ссылка на категорию поставщика |
| `barcode` | varchar(255) | YES | Штрих-код (уникальный) |
| `is_original` | tinyint(1) | NO (default 0) | 1 — оригинал, 0 — аналог |
| `created_at` | datetime | NO | Дата создания |
| `updated_at` | datetime | NO | Дата последнего обновления |

**Индексы:**
- `PRIMARY KEY (id)`
- `UNIQUE KEY uk_article_brand (article, brand_id)`
- `UNIQUE KEY uk_barcode (barcode)`
- `KEY idx_brand (brand_id)`
- `KEY idx_category (vendor_category_id)`
- `KEY idx_is_original (is_original)`

**Связи:**
- `CONSTRAINT fk_p_brand FOREIGN KEY (brand_id) REFERENCES brands (id)`
- `CONSTRAINT fk_p_category FOREIGN KEY (vendor_category_id) REFERENCES vendor_categories (id)`

---

## 5. Таблица `product_attributes`

**Назначение:** Хранение дополнительных атрибутов товаров (ключ-значение).

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `id` | bigint | NO | Первичный ключ, автоинкремент |
| `product_id` | bigint | NO | Ссылка на товар |
| `attribute_id` | bigint | NO | Идентификатор атрибута (ссылка на внешнюю таблицу `attributes`) |
| `value` | text | YES | Значение атрибута |

**Индексы:**
- `PRIMARY KEY (id)`
- `UNIQUE KEY uk_product_attr (product_id, attribute_id)`
- `KEY idx_attr (attribute_id)`

**Связи:**
- `CONSTRAINT fk_pa_product FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE`
- `CONSTRAINT fk_pa_attr FOREIGN KEY (attribute_id) REFERENCES attributes (id) ON DELETE RESTRICT`

---

## 6. Таблица `product_crosses`

**Назначение:** Связи заменяемости (кроссы) — аналог ссылается на оригинал.

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `product_id` | bigint | NO | ID товара-аналога |
| `original_id` | bigint | NO | ID оригинального товара |

**Индексы:**
- `PRIMARY KEY (product_id, original_id)`
- `KEY idx_original (original_id)`

**Связи:**
- `CONSTRAINT fk_cross_product FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE`
- `CONSTRAINT fk_cross_original FOREIGN KEY (original_id) REFERENCES products (id) ON DELETE CASCADE`

---

## 7. Таблица `product_oem`

**Назначение:** Связь товаров с OEM-кодами.

| Поле | Тип | Null | Описание |
|------|-----|------|-----------|
| `product_id` | bigint | NO | Ссылка на товар |
| `oem_id` | bigint | NO | Ссылка на OEM-код (таблица `oem_codes`) |

**Индексы:**
- `PRIMARY KEY (product_id, oem_id)`
- `KEY idx_oem (oem_id)`

**Связи:**
- `CONSTRAINT fk_po_product FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE`
- `CONSTRAINT fk_po_oem FOREIGN KEY (oem_id) REFERENCES oem_codes (id) ON DELETE CASCADE`

---

## 8. Связи между таблицами (визуально)

```
brands (id) <─── products.brand_id
vendor_categories (id) <─── products.vendor_category_id

products (id) ───> product_attributes.product_id
products (id) ───> product_crosses.product_id (аналог)
products (id) ───> product_crosses.original_id (оригинал)
products (id) ───> product_oem.product_id

attributes (id) <─── product_attributes.attribute_id
oem_codes (id) <─── product_oem.oem_id

vendor_categories.parent_id ───> vendor_categories.id (самореференция)
```

---

## 9. Примечания

1. **Аналоги и оригиналы:**
    - Если `products.is_original = 1` — товар является оригиналом.
    - Если `is_original = 0` — товар-аналог.
    - Связь «аналог → оригинал» хранится в `product_crosses`.

2. **Каскадные удаления:**
    - Удаление `products` удаляет связанные `product_attributes`, `product_crosses`, `product_oem` (CASCADE).
    - Удаление `vendor_categories` устанавливает `NULL` в `products.vendor_category_id`.
    - Удаление `brands` запрещено, если есть связанные товары (RESTRICT).

3. **Внешние таблицы:**
    - Таблица `attributes` — не описана в коде, но используется в `product_attributes`.
    - Таблица `oem_codes` — не описана, но используется в `product_oem`.