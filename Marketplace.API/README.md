# Marketplace.API — учебный маркетплейс

API написано на ASP.NET Core Minimal API и Entity Framework Core для существующей базы SQL Server `WONGG`.

## 1. Что нужно установить

- Visual Studio 2026 с рабочей нагрузкой ASP.NET и разработка веб-приложений (или совместимая среда разработки);
- .NET 10 SDK;
- SQL Server Express и SQL Server Management Studio.

## 2. Подготовка базы данных

Следуйте [инструкции запуска](../README.md). При первом запуске сервер создаёт базу WONGG в SQL Server Express. При следующих запусках он проверяет ключи таблиц и заполняет только пустые описания демонстрационных товаров. Импорт прежней базы отключён по умолчанию.

## 3. Запуск API

Откройте `Marketplace.API.csproj` в Visual Studio и нажмите F5. При запуске откроется Swagger:

```text
https://localhost:7043/swagger
```

Либо запустите в терминале из папки проекта:

```bash
dotnet restore
dotnet run
```

## 4. Учётные записи

При создании WONGG сервер создаёт пользователя admin с паролем из локальной конфигурации. Покупатель регистрируется через WPF. В базе хранятся хеши PBKDF2 с солью.

## 5. Как пользоваться авторизацией в Swagger

1. Выполните `POST /api/auth/login` с логином и паролем.
2. Скопируйте значение `token` из ответа.
3. Нажмите **Authorize** в Swagger.
4. Вставьте токен в поле в формате `Bearer ВАШ_ТОКЕН`.
5. Нажмите **Authorize**, затем **Close**.

После этого доступны методы, требующие авторизации. Методы `/api/admin/...` доступны только роли `Администратор`.

## 6. Основные маршруты

### Авторизация

- `POST /api/auth/register` — регистрация.
- `POST /api/auth/login` — вход.

### Каталог (доступен гостю)

- `GET /api/categories` — категории.
- `GET /api/products` — товары; параметры `search`, `categoryId`, `minPrice`, `maxPrice`, `availableOnly`.
- `GET /api/products/{id}` — карточка товара.
- `GET /api/products/{id}/reviews` — отзывы товара.
- `GET /api/pickup-points` — активные ПВЗ.
- `GET /api/delivery-methods` — способы получения.

Пример фильтрации:

```text
GET /api/products?search=наушники&categoryId=1&minPrice=1000&maxPrice=5000&availableOnly=true
```

### Корзина (нужна авторизация)

- `GET /api/cart` — содержимое корзины и итоговая сумма.
- `POST /api/cart/items` — добавить товар.
- `PUT /api/cart/items/{itemId}` — изменить количество.
- `DELETE /api/cart/items/{itemId}` — удалить позицию.

### Избранное (нужна авторизация)

- `GET /api/favorites` — избранное.
- `POST /api/favorites/{productId}` — добавить.
- `DELETE /api/favorites/{productId}` — удалить.
- `POST /api/favorites/{productId}/to-cart` — перенести в корзину.

### Заказы (нужна авторизация)

- `POST /api/orders/buy-now` — купить один товар.
- `POST /api/orders/from-cart` — оформить корзину.
- `GET /api/orders?sort=new` — сначала новые.
- `GET /api/orders?sort=old` — сначала старые.
- `GET /api/orders/{orderId}` — подробности заказа.
- `POST /api/orders/{orderId}/cancel` — отменить заказ, пока он не передан в доставку/выдачу.

Порог получения проверяется на сервере: при сумме до 600 рублей включительно доступен только самовывоз; при сумме больше 600 рублей доступны доставка и самовывоз. `DeliveryMethodId`: `1` — доставка, `2` — самовывоз.

### Отзывы (чтение доступно гостю)

- `GET /api/products/{id}/reviews` — читать отзывы.
- `POST /api/products/{id}/reviews` — оставить отзыв (нужна авторизация).

### Администратор

Все методы ниже требуют JWT администратора.

- `POST /api/admin/products` — добавить товар.
- `PUT /api/admin/products/{id}` — изменить товар.
- `DELETE /api/admin/products/{id}` — снять товар с продажи, запись не удаляется из-за истории заказов.
- `POST /api/admin/products/{id}/image` — загрузить изображение.
- `POST /api/admin/categories` — добавить категорию.
- `PUT /api/admin/categories/{id}` — изменить категорию.
- `DELETE /api/admin/categories/{id}` — удалить пустую категорию.
- `GET /api/admin/pickup-points` — все ПВЗ.
- `POST /api/admin/pickup-points` — добавить ПВЗ.
- `PUT /api/admin/pickup-points/{id}` — изменить ПВЗ.
- `DELETE /api/admin/pickup-points/{id}` — отключить ПВЗ.
- `GET /api/admin/statuses` — список статусов.
- `GET /api/admin/orders` — все заказы.
- `PUT /api/admin/orders/{id}/status` — изменить статус.
- `GET /api/admin/reviews` — все отзывы.
- `DELETE /api/admin/reviews/{id}` — удалить отзыв.

## 7. Форматы запросов

Регистрация:

```json
{
  "login": "newuser",
  "password": "<ваш пароль>",
  "confirmPassword": "<ваш пароль>"
}
```

Добавление товара в корзину:

```json
{
  "productId": 1,
  "quantity": 2
}
```

Оформление самовывоза:

```json
{
  "deliveryMethodId": 2,
  "deliveryAddress": null,
  "pickupPointId": 1
}
```

Оформление доставки:

```json
{
  "deliveryMethodId": 1,
  "deliveryAddress": "г. Москва, ул. Ленина, д. 10",
  "pickupPointId": null
}
```

Оценка и отзыв:

```json
{
  "rating": 5,
  "reviewText": "Хороший товар."
}
```

## 8. Изображения

Файлы, загруженные через административный метод загрузки, сохраняются в `wwwroot/Images`. В БД записывается относительный путь `Images/имя-файла.jpg`. Для просмотра файл доступен, например, по адресу:

```text
https://localhost:7043/Images/имя-файла.jpg
```

Шесть стартовых фотографий встроены в клиент. Загруженные администратором изображения имеют приоритет.
