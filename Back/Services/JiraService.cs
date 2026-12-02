using System.Text;

namespace Back.Services;

public class JiraService : IDisposable
{
    private readonly string _url;
    private readonly HttpClient _client;

    public JiraService(string url, string token)
    {
        _url = url;
        _client = new();
        _client.DefaultRequestHeaders.Authorization = new("Bearer", PassWorkService.Decrypt(token));
    }

    public JiraService(IHttpClientFactory clientFactory, string url, string token)
    {
        _url = url;
        _client = clientFactory.CreateClient("cmdb");
        //_client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        _client.DefaultRequestHeaders.Authorization = new("Bearer", PassWorkService.Decrypt(token));
    }

    /// <summary>
    /// Создать заявку
    /// </summary>
    public async Task<string> CreateIssue(string login, string ticketUrl, string serviceDeskId, string requestTypeId, string service, string turn, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/rest/servicedeskapi/request")
        {
            Content = new StringContent(new
            {
                serviceDeskId,
                requestTypeId,
                raiseOnBehalfOf = login,
                requestFieldValues = new
                {
#if DEBUG
                    customfield_49800 = ticketUrl,
#else
                    customfield_51403 = ticketUrl,
#endif
                    customfield_23501 = new[]
                    {
                        new
                        {
                            key = service
                        }
                    },
                    customfield_23503 = new[]
                    {
                        new
                        {
                            key = turn
                        }
                    },
#if !DEBUG
                    customfield_26513 = new
                    {
                        id = "27029"
                    }
#endif
                }
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
        return (await response.Content.ReadAsStringAsync(ct)).JsonDeserialize(new JiraRoot()).IssueKey;
    }

    /// <summary>
    /// Добавить комментарий к заявке
    /// </summary>
    public async Task AddComment(string key, string comment, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/rest/api/2/issue/{key}/comment")
        {
            Content = new StringContent(new
            {
                body = comment
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
    }

    /// <summary>
    /// Назначить заявку
    /// </summary>
    public async Task AssignIssue(string key, string group, string? assignee, string? comment, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{_url}/rest/api/2/issue/{key}")
        {
            Content = new StringContent(new
            {
                update = new
                {
                    customfield_25801 = new[]
                    {
                        new
                        {
                            set = new[]
                            {
                                new
                                {
                                    key = group
                                }
                            }
                        }
                    },
                    assignee = new[]
                    {
                        new
                        {
                            set = new
                            {
                                name = assignee
                            }
                        }
                    },
                    comment = comment != null ? new[]
                                        {
                        new
                        {
                            add = new
                            {
                                body = comment
                            }
                        }
                    } : []
                }
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
    }

    /// <summary>
    /// Переоткрыть заявку (↑ Вернуть в работу)
    /// </summary>
    public async Task ReOpenIssue(string key, string reOpenTransition, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/rest/api/2/issue/{key}/transitions")
        {
            Content = new StringContent(new
            {
                transition = new
                {
                    id = reOpenTransition
                }
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
    }

    /// <summary>
    /// Закрыть заявку (√ Закрыть, √ Завершено)
    /// </summary>
    public async Task CloseIssue(string key, string? comment, string closeTransition, CancellationToken ct = default)
    {
        comment ??= "Закрыто";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/rest/api/2/issue/{key}/transitions")
        {
            Content = new StringContent(new
            {
                transition = new
                {
                    id = closeTransition
                },
                update = comment != null ? new
                {
                    comment = new[]
                    {
                        new
                        {
                            add = new
                            {
                                body = comment
                            }
                        }
                    }
                } : null,
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
    }
    /// <summary>
    /// Получить переходы заявки
    /// </summary>
    public async Task<JiraTransition[]> GetTransitionsIssue(string key, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_url}/rest/api/2/issue/{key}/transitions");
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
        return (await response.Content.ReadAsStringAsync(ct)).JsonDeserialize(new JiraRoot()).Transitions;
    }

    /// <summary>
    /// Получить статус заявки
    /// </summary>
    public async Task<JiraStatus> GetStatusIssue(string key, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_url}/rest/api/2/issue/{key}?fields=status");
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
        return (await response.Content.ReadAsStringAsync(ct)).JsonDeserialize(new JiraRoot()).Fields.Status;
    }

    /// <summary>
    /// Получить объекты по дате
    /// </summary>
    public async Task<string> GetInsightObjects(string schemaId, string typeId, string[] attributes, DateTime last, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/rest/insight/1.0/object/navlist/iql")
        {
            Content = new StringContent(new
            {
                objectSchemaId = schemaId,
                objectTypeId = typeId,
                resultsPerPage = 1000,
                page = 1,
                asc = "1",
                includeAttributes = true,
                iql = string.Format("Updated > \"{0}\"", last.ToString("O")),
                attributesToDisplay = new
                {
                    attributesToDisplayIds = attributes
                }
            }.JsonSerialize(), Encoding.UTF8, "application/json")
        };
        using var response = await _client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync(ct));
        return await response.Content.ReadAsStringAsync(ct);
    }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }

    private class JiraRoot
    {
        public string IssueKey { get; set; } = string.Empty;
        public JiraFields Fields { get; set; } = new();
        public JiraTransition[] Transitions { get; set; } = [];
    }

    private class JiraFields
    {
        public JiraStatus Status { get; set; } = new();
    }

    public class JiraStatus
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public class JiraTransition
    {
        public string Id { get; set; } = string.Empty;
        public JiraStatus To { get; set; } = new();
    }
}