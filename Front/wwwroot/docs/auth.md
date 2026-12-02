# [API] Auth — подключение к Back

Запросы к данным отправляются на HTTPS-адрес сервиса **Back**. На этом же адресе по пути `/cmdb` доступен Swagger UI, а по `/swagger/cmdb/swagger.json` — описание API. Токен выдаёт настроенный поставщик удостоверений.

## Получить токен для интеграции

Для сервисной интеграции нужны зарегистрированный в HexBox сервис, его OAuth-клиент и назначенные права. Получите у администратора адрес Back, адрес издателя токенов (включая путь к realm), идентификатор клиента и способ получения его секрета. Для обычной сервисной учётной записи также нужен GUID пользователя HexBox, от имени которого выполняется работа.

Пример для PowerShell читает настройки из переменных окружения. В `HEXBOX_BACK_URL` укажите адрес Back без `/api`, в `HEXBOX_ISSUER` — адрес издателя без конечного пути выдачи токена. Передайте секрет через окружение процесса из хранилища вашей интеграции.

```powershell
$back = $env:HEXBOX_BACK_URL.TrimEnd('/')
$issuer = $env:HEXBOX_ISSUER.TrimEnd('/')
$form = @{
    grant_type    = 'client_credentials'
    client_id     = $env:HEXBOX_CLIENT_ID
    client_secret = $env:HEXBOX_CLIENT_SECRET
}
$token = Invoke-RestMethod -Method Post -Uri "$issuer/protocol/openid-connect/token" -ContentType 'application/x-www-form-urlencoded' -Body $form
$headers = @{
    Authorization  = "Bearer $($token.access_token)"
    'cmdb-user-id' = $env:HEXBOX_USER_ID
}
```

Для пользовательского access token, выданного настроенным пользовательским провайдером, передайте только заголовок `Authorization: Bearer <access_token>`. В этом режиме Back определяет пользователя по токену. Команды каталога с заголовком `cmdb-action-id` доступны сервисной схеме.

## Проверить подключение

В той же сессии запросите метаданные справочника «Типы площадок». Переменные `$back` и `$headers` из этой инструкции используются в остальных примерах.

```powershell
Invoke-RestMethod -Method Get -Uri "$back/api/sitetype/meta" -Headers $headers
```

При успехе вернётся описание типа и его полей. При `401` проверьте издателя и срок действия токена. По истечении срока запросите новый токен и обновите заголовок. При `403` проверьте назначенные права и допустимую для операции схему входа. Для сервисного вызова также проверьте регистрацию сервиса и переданный идентификатор пользователя. [Чтение данных](/documents/get)
