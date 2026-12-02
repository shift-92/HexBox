# [API] Get — чтение каталога

`GET /api/{тип}` возвращает выбранные поля объектов. Имена типов и запросы можно посмотреть в Swagger UI на Back по пути `/cmdb`. Для конкретного типа доступен `GET /api/{тип}/meta`. Подготовьте в PowerShell переменные `$back` и `$headers`. [Подключение к Back](/documents/auth)

## Выбрать поля и найти записи

Следующий запрос ищет типы площадок по части названия и выводит первую страницу. Параметры выборки используют выражения Dynamic LINQ. Кодируйте каждое выражение при добавлении в URL.

```powershell
$select = [uri]::EscapeDataString('new(Id, Name)')
$where = [uri]::EscapeDataString('Name.Contains("ЦОД")')
$uri = "$back/api/sitetype?select=$select&where=$where&order=Name&page=0&size=20"
$result = Invoke-RestMethod -Method Get -Uri $uri -Headers $headers
$result.content | Format-Table id, name
$result.total
```

В `content` находятся строки, в `total` — количество всех совпадений по фильтру. Если совпадений нет, сервер вернёт пустой массив. Запрос с отсутствующим `select` получает ответ `400`.

| Параметр | Как использовать |
| --- | --- |
| `select` | Обязательное выражение выборки, например `new(Id, Name)`. Можно дать полю связанного объекта имя через `as`. |
| `where` | Условие отбора, например `Name == "ЦОД"`. |
| `order` | Порядок строк, например `Name desc`. Для сортировки по последовательности используйте `SequenceId`. Сортировка по `Id` отклоняется. |
| `page`, `size` | Нумерация с нуля. По умолчанию размер 100, максимум 5000. С `page=0&size=0` можно получить только количество. |
| `cursor` | Значение `nextCursor` для продолжения выборки с поддерживаемой сортировкой. Передавайте с положительным `size` и без `page`. |
| `history` | Момент снимка в UTC, например `2026-01-15T10:00:00Z`. Доступен для типов с историей и при наличии прав на исторические данные. |

## Последовательно прочитать страницы

Если не задавать сортировку, Back упорядочит строки по `SequenceId`. Сохраните тот же тип, фильтр и порядок во всех запросах. Для перехода по номеру с подсчётом общего количества используйте `page`. Для последовательного чтения можно обходиться без этого подсчёта.

```powershell
$select = [uri]::EscapeDataString('new(Id, Name)')
$first = "$back/api/sitetype?select=$select&size=100"
$uri = $first
do {
    $result = Invoke-RestMethod -Method Get -Uri $uri -Headers $headers
    $result.content | Select-Object id, name
    if ($result.nextCursor) {
        $uri = "$first&cursor=$([uri]::EscapeDataString($result.nextCursor))"
    }
} while ($result.nextCursor)
```

Если сервер отклоняет выражение с `400`, проверьте имя поля и синтаксис. При `403` проверьте доступ к полям выборки, фильтра и сортировки. [Пример чтения связанных данных](/documents/graphql)
