# [API] GraphQL — как запросить связанные данные

В текущей версии HexBox отдельного маршрута GraphQL нет. Чтобы получить площадку вместе с названием её типа, вызовите `GET /api/site` и перечислите нужные поля в параметре `select`.

## Площадка и тип площадки одним запросом

У площадки есть собственное поле `Name` и ссылка `Type`. Выражение `Type.Name as SiteTypeName` возвращает название типа под отдельным именем. Для запроса нужны права чтения соответствующих полей. Подготовьте `$back` и `$headers` по инструкции подключения. [Подключение к Back](/documents/auth)

```powershell
$select = [uri]::EscapeDataString('new(Id, Name, Type.Name as SiteTypeName)')
$result = Invoke-RestMethod -Method Get -Uri "$back/api/site?select=$select&page=0&size=10" -Headers $headers
$result.content | Format-Table id, name, siteTypeName
```

Например, для площадки «Учебная» типа «ЦОД» в одной строке будут её идентификатор, `name` со значением «Учебная» и `siteTypeName` со значением «ЦОД». Этот же запрос можно ограничить фильтром или разбить на страницы. [Параметры GET](/documents/get)
