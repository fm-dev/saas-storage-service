param(
    [uri]$BaseUrl = 'http://localhost:5071/'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$client.Timeout = [TimeSpan]::FromSeconds(20)

try {
    $endpoint = New-Object System.Uri($BaseUrl, '/graphql')
    $cases = @(
        @{ Kind = 'unknown'; Query = '{ unknownFieldForTest }' },
        @{ Kind = 'shape'; Query = '{ schema: __type(name: "Query") { fields { name args { name } } } }' },
        @{ Kind = 'shape'; Field = 'createdocument'; Query = '{ schema: __type(name: "Mutation") { fields { name args { name } } } }' },
        @{ Kind = 'invalid'; Field = 'createdocument'; ErrorCode = 'ssmf-400-1001'; Query = 'mutation { createdocument(request: { userId: 0, title: "Invoice", category: "Finance", fileName: "invoice.pdf", objectKey: "documents/invoice.pdf", bucketName: "documents", mimeType: "application/pdf", fileSize: 128 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; Field = 'createdocument'; ErrorCode = 'ssmf-400-1005'; Query = 'mutation { createdocument(request: { userId: 1, title: " ", category: "Finance", fileName: "invoice.pdf", objectKey: "documents/invoice.pdf", bucketName: "documents", mimeType: "application/pdf", fileSize: 128 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'documents'; Limit = 1; Query = '{ inquerydocuments(request: { userId: 1, page: 1, pageSize: 1 }) { responseMessage status errorCode data { id userId title category description fileName mimeType fileSize createdAt updatedAt } } }' },
        @{ Kind = 'documents'; Limit = 1; Query = '{ inquerydocuments(request: { userId: 1, page: 2, pageSize: 1 }) { responseMessage status errorCode data { id userId } } }' },
        @{ Kind = 'documents'; Limit = 20; Query = '{ inquerydocuments(request: { userId: 1 }) { responseMessage status errorCode data { id userId } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1001'; Query = '{ inquerydocuments(request: { userId: 0 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1002'; Query = '{ inquerydocuments(request: { userId: 1, page: 0 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1002'; Query = '{ inquerydocuments(request: { userId: 1, page: -1 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1003'; Query = '{ inquerydocuments(request: { userId: 1, pageSize: 0 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1003'; Query = '{ inquerydocuments(request: { userId: 1, pageSize: 101 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'invalid'; ErrorCode = 'ssmf-400-1004'; Query = '{ inquerydocuments(request: { userId: 1, page: 2147483647, pageSize: 100 }) { responseMessage status errorCode data { id } } }' },
        @{ Kind = 'parallel'; Query = '{ first: inquerydocuments(request: { userId: 1, pageSize: 1 }) { responseMessage status errorCode data { id userId } } second: inquerydocuments(request: { userId: 2, pageSize: 1 }) { responseMessage status errorCode data { id userId } } }' }
    )
    foreach ($case in $cases) {
        $fieldName = if ($case.Field) { $case.Field } else { 'inquerydocuments' }
        $body = @{ query = $case.Query } | ConvertTo-Json -Compress
        $content = New-Object System.Net.Http.StringContent($body, [System.Text.Encoding]::UTF8, 'application/json')
        try {
            $response = $client.PostAsync($endpoint, $content).GetAwaiter().GetResult()
            try {
                $result = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
                if ($case.Kind -eq 'shape') {
                    $documentsField = @($result.data.schema.fields | Where-Object { $_.name -eq $fieldName })
                    if ($result.errors -or $documentsField.Count -ne 1 -or
                        @($documentsField[0].args).Count -ne 1 -or $documentsField[0].args[0].name -ne 'request') {
                        throw 'The documents resolver must accept only one Application request argument.'
                    }
                }
                elseif ($case.Kind -eq 'documents') {
                    $documents = $result.data.inquerydocuments
                    if ([int]$response.StatusCode -ne 200 -or $result.errors -or $documents.status -ne $true -or
                        $documents.responseMessage -ne 'Success' -or $null -ne $documents.errorCode -or $null -eq $documents.data -or
                        @($documents.data).Count -gt $case.Limit -or
                        @($documents.data | Where-Object { $_.userId -ne 1 }).Count -gt 0) {
                        throw 'GraphQL documents query failed its result, owner, or page-limit check.'
                    }
                }
                elseif ($case.Kind -eq 'parallel') {
                    if ([int]$response.StatusCode -ne 200 -or $result.errors -or
                        $result.data.first.status -ne $true -or $result.data.second.status -ne $true -or
                        $result.data.first.responseMessage -ne 'Success' -or $result.data.second.responseMessage -ne 'Success' -or
                        $null -ne $result.data.first.errorCode -or $null -ne $result.data.second.errorCode -or
                        $null -eq $result.data.first.data -or $null -eq $result.data.second.data) {
                        throw 'Parallel document resolvers failed; check DI scope isolation.'
                    }
                }
                elseif ($case.Kind -eq 'invalid') {
                    $errorResponse = $result.data.$fieldName
                    if ([int]$response.StatusCode -ne 200 -or $result.errors -or $errorResponse.status -ne $false -or
                        [string]::IsNullOrWhiteSpace($errorResponse.responseMessage) -or $null -ne $errorResponse.data -or
                        $errorResponse.errorCode -ne $case.ErrorCode) {
                        throw 'Invalid document arguments must return an error base response with a message and null data.'
                    }
                }
                elseif (-not $result.errors -or $null -ne $result.data) {
                    throw 'GraphQL must reject unknown fields.'
                }
            }
            finally {
                $response.Dispose()
            }
        }
        finally {
            $content.Dispose()
        }
    }
    Write-Output 'GraphQL checks passed: query/mutation request input, create validation, defaults, success/error envelopes, schema errors, and parallel resolvers.'
}
finally {
    $client.Dispose()
}
