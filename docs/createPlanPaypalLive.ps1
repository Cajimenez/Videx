$id = "Ae3kXYWlJNbn8CrkZZAsdseOtwx_QIFZNQIfKmvMuUyNkTRpjnkFMKl-6ZOECE8_kiYJuf6kca0k5j2m"
$secret = "EO-em5wH97EJ5DCZrLAIGXfB4w8nUIHEcrFGAby3uW6u-ywS2-8_G8H9G8hK8-O9MF98AOFBJBSsGwnb"
$base = "https://api-m.paypal.com"

$b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${id}:${secret}"))
$token = (Invoke-RestMethod "$base/v1/oauth2/token" -Method POST `
  -Headers @{Authorization="Basic $b64"} `
  -ContentType "application/x-www-form-urlencoded" `
  -Body "grant_type=client_credentials").access_token

$prod = Invoke-RestMethod "$base/v1/catalogs/products" -Method POST `
  -Headers @{Authorization="Bearer $token"; "Content-Type"="application/json"; "PayPal-Request-Id"=[Guid]::NewGuid()} `
  -Body '{"name":"Videx Monthly","type":"SERVICE","category":"SOFTWARE"}'
Write-Host "Product: $($prod.id)"

$plan = Invoke-RestMethod "$base/v1/billing/plans" -Method POST `
  -Headers @{Authorization="Bearer $token"; "Content-Type"="application/json"; "PayPal-Request-Id"=[Guid]::NewGuid()} `
  -Body "{`"product_id`":`"$($prod.id)`",`"name`":`"Videx Monthly Plan`",`"status`":`"ACTIVE`",`"billing_cycles`":[{`"frequency`":{`"interval_unit`":`"MONTH`",`"interval_count`":1},`"tenure_type`":`"REGULAR`",`"sequence`":1,`"total_cycles`":0,`"pricing_scheme`":{`"fixed_price`":{`"value`":`"40`",`"currency_code`":`"USD`"}}}],`"payment_preferences`":{`"auto_bill_outstanding`":true,`"payment_failure_threshold`":3}}"
Write-Host "Plan ID: $($plan.id)"
