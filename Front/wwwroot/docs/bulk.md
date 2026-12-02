# [API] Bulk — изменить несколько записей

`POST /api/{тип}/BulkAction` принимает JSON-массив. Каждый элемент содержит `id` строки и свой `document` с операциями JSON Patch. В примере сервис отправляет одну команду каталога для двух ВМ. Групповое редактирование должно поддерживаться типом, а пользователю нужны права на изменение ВМ и поля **Описание**. [Подключение к Back](/documents/auth)

## Выбрать строки и проверить исходные значения

В учебной базе замените `demo-vm-01` и `demo-vm-02` на имена двух ВМ, описания которых хотите изменить. Выполните запрос с `$back` и `$headers` из раздела Auth и проверьте обе строки перед записью.

```powershell
$select = [uri]::EscapeDataString('new(Id, Name, Description)')
$where = [uri]::EscapeDataString('Name == "demo-vm-01" or Name == "demo-vm-02"')
$page = Invoke-RestMethod -Uri "$back/api/vm?select=$select&where=$where&page=0&size=2" -Headers $headers
if ($page.total -ne 2) { throw 'Проверьте имена двух учебных ВМ.' }
$page.content | Format-Table id, name, description
```

## Отправить общее изменение

Для каждого GUID передайте прочитанное описание в `test` и новое в `replace`. Формируйте JSON сериализатором, чтобы сохранить различие между пустой строкой и `null`.

```powershell
$items = foreach ($vm in $page.content) {
    @{
        id = $vm.id
        document = @(
            @{ op = 'test';    path = '/Description'; value = $vm.description }
            @{ op = 'replace'; path = '/Description'; value = 'Учебный стенд' }
        )
    }
}
$actionId = [guid]::NewGuid()
$writeHeaders = $headers.Clone()
$writeHeaders['cmdb-action-id'] = $actionId.ToString()
$body = ConvertTo-Json -InputObject $items -Depth 5
Invoke-RestMethod -Method Post -Uri "$back/api/vm/BulkAction" -Headers $writeHeaders -ContentType 'application/json; charset=utf-8' -Body $body
```

Сервер применяет такую команду в одной транзакции. При успехе вернётся `200 OK` с GUID команды. Если исходное значение хотя бы одной строки изменилось, сервер вернёт `409` и откатит весь пакет. Перечитайте обе строки, прежде чем готовить новую команду.

## Проверить результат после обрыва связи

Для проверки используйте GUID **первой строки отправленного массива**, тот же идентификатор команды и пользователя. Ответ `true` подтверждает сохранение пакета.

```powershell
$firstId = $items[0].id
Invoke-RestMethod -Uri "$back/api/vm/CatalogCommand/$firstId/$actionId/Update" -Headers $headers
```

При повторной отправке исходного пакета сохраните его состав, порядок строк, тело и идентификатор команды. Пустой набор, повторяющиеся GUID или неподдерживаемый тип группового изменения приводят к `400`. При `403` проверьте права на тип и поля.

Без заголовка `cmdb-action-id` обычный `BulkAction` принимает такой же массив строк с документами, а успешный ответ имеет пустое тело. Проверка результата по GUID команды относится к варианту с заголовком. [Изменение одной записи](/documents/action)
