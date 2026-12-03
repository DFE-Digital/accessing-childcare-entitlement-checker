resource "azurerm_cdn_frontdoor_profile" "frontdoor-web-profile" {
  name                = "${local.prefix}-web-fd-profile"
  resource_group_name = azurerm_resource_group.web-rg.name
  sku_name            = "${var.azure_frontdoor_sku}_AzureFrontDoor"
  tags                = local.common_tags

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.frontdoor_identity.id]
  }
}

resource "azurerm_cdn_frontdoor_origin_group" "frontdoor-origin-group" {
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  name                     = "${local.prefix}-web-fd-origin-group"
  session_affinity_enabled = false

  restore_traffic_time_to_healed_or_new_endpoint_in_minutes = 0

  load_balancing {
    sample_size                 = 4
    successful_samples_required = 2
  }

  health_probe {
    path                = "/health"
    request_type        = "GET"
    protocol            = "Https"
    interval_in_seconds = 5
  }
}

# Update the origin group to enable authentication, so if necessary it can speak to the shutter setup
resource "azapi_update_resource" "frontdoor_origin_group_auth" {
  type        = "Microsoft.Cdn/profiles/originGroups@2026-07-01"
  resource_id = azurerm_cdn_frontdoor_origin_group.frontdoor-origin-group.id

  body = {
    properties = {
      authentication = {
        type                   = "UserAssignedIdentity"
        scope                  = "https://storage.azure.com/.default"
        tokenDestinationHeader = "Authorization" # checkov:skip=CKV_SECRET_6:Authorization is an HTTP header name, not a secret.
        userAssignedIdentity = {
          id = azurerm_user_assigned_identity.frontdoor_identity.id
        }
      }
    }
  }
}

resource "azurerm_cdn_frontdoor_origin" "frontdoor-web-origin" {
  cdn_frontdoor_origin_group_id  = azurerm_cdn_frontdoor_origin_group.frontdoor-origin-group.id
  certificate_name_check_enabled = true
  host_name                      = azurerm_linux_web_app.web-app-service.default_hostname
  http_port                      = 80
  https_port                     = 443
  origin_host_header             = azurerm_linux_web_app.web-app-service.default_hostname
  priority                       = 1
  weight                         = 1
  name                           = "${local.prefix}-web-fd-origin"
  enabled                        = true
}

# This is the same as the below `frontdoor-shutter-origin` but is added to the primary "web" origin group as a lower priority
resource "azurerm_cdn_frontdoor_origin" "frontdoor-maintenance-origin" {
  cdn_frontdoor_origin_group_id  = azurerm_cdn_frontdoor_origin_group.frontdoor-origin-group.id
  certificate_name_check_enabled = false
  host_name                      = azurerm_storage_account.shutter.primary_blob_host
  http_port                      = 80
  https_port                     = 443
  origin_host_header             = azurerm_storage_account.shutter.primary_blob_host
  priority                       = 2
  weight                         = 1
  name                           = "${local.prefix}-maintenance-fd-origin"
  enabled                        = true
}

resource "azurerm_cdn_frontdoor_endpoint" "frontdoor-web-endpoint" {
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  name                     = "${local.prefix}-web-fd-endpoint"
  tags                     = local.common_tags
}

resource "azurerm_cdn_frontdoor_route" "frontdoor-web-route" {
  name                          = "${local.prefix}-web-fd-route"
  cdn_frontdoor_endpoint_id     = azurerm_cdn_frontdoor_endpoint.frontdoor-web-endpoint.id
  cdn_frontdoor_origin_group_id = var.service_shuttered ? azurerm_cdn_frontdoor_origin_group.shutter-origin-group.id : azurerm_cdn_frontdoor_origin_group.frontdoor-origin-group.id
  cdn_frontdoor_origin_ids      = var.service_shuttered ? [azurerm_cdn_frontdoor_origin.frontdoor-shutter-origin.id] : [azurerm_cdn_frontdoor_origin.frontdoor-web-origin.id]
  cdn_frontdoor_rule_set_ids = var.service_shuttered ? [
    azurerm_cdn_frontdoor_rule_set.security_rules.id,
    azurerm_cdn_frontdoor_rule_set.shutter_rules.id
    ] : [
    azurerm_cdn_frontdoor_rule_set.security_rules.id
  ]
  cdn_frontdoor_origin_path = var.service_shuttered ? "/shutter" : null
  enabled                   = true

  forwarding_protocol    = "HttpsOnly"
  https_redirect_enabled = true
  patterns_to_match      = ["/*"]
  supported_protocols    = ["Http", "Https"]

  cdn_frontdoor_custom_domain_ids = flatten([
    azurerm_cdn_frontdoor_custom_domain.fd-custom-domain[*].id,
    azurerm_cdn_frontdoor_custom_domain.fd-service-custom-domain[*].id
  ])

  link_to_default_domain = var.education_custom_domain == "" && var.service_custom_domain == ""
}

resource "azurerm_cdn_frontdoor_origin_group" "shutter-origin-group" {
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  name                     = "${local.prefix}-shutter-fd-origin-group"
  session_affinity_enabled = false

  load_balancing {
    sample_size                 = 4
    successful_samples_required = 2
  }
}

resource "azapi_update_resource" "shutter_origin_group_auth" {
  type        = "Microsoft.Cdn/profiles/originGroups@2026-07-01"
  resource_id = azurerm_cdn_frontdoor_origin_group.shutter-origin-group.id

  body = {
    properties = {
      authentication = {
        type                   = "UserAssignedIdentity"
        scope                  = "https://storage.azure.com/.default"
        tokenDestinationHeader = "Authorization" # checkov:skip=CKV_SECRET_6:Authorization is an HTTP header name, not a secret.
        userAssignedIdentity = {
          id = azurerm_user_assigned_identity.frontdoor_identity.id
        }
      }
    }
  }
}

resource "azurerm_cdn_frontdoor_origin" "frontdoor-shutter-origin" {
  cdn_frontdoor_origin_group_id  = azurerm_cdn_frontdoor_origin_group.shutter-origin-group.id
  certificate_name_check_enabled = false
  host_name                      = azurerm_storage_account.shutter.primary_blob_host
  http_port                      = 80
  https_port                     = 443
  origin_host_header             = azurerm_storage_account.shutter.primary_blob_host
  priority                       = 1
  weight                         = 1
  name                           = "${local.prefix}-shutter-fd-origin"
  enabled                        = true
}

resource "azurerm_cdn_frontdoor_security_policy" "frontdoor-web-security-policy" {
  name                     = "${local.prefix}-web-fd-security-policy"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id

  security_policies {
    firewall {
      cdn_frontdoor_firewall_policy_id = azurerm_cdn_frontdoor_firewall_policy.web_firewall_policy.id

      association {
        domain {
          cdn_frontdoor_domain_id = azurerm_cdn_frontdoor_endpoint.frontdoor-web-endpoint.id
        }

        dynamic "domain" {
          for_each = var.education_custom_domain == "" ? [] : ["apply"]
          content {
            cdn_frontdoor_domain_id = azurerm_cdn_frontdoor_custom_domain.fd-custom-domain[0].id
          }
        }

        dynamic "domain" {
          for_each = var.service_custom_domain == "" ? [] : ["apply"]
          content {
            cdn_frontdoor_domain_id = azurerm_cdn_frontdoor_custom_domain.fd-service-custom-domain[0].id
          }
        }

        patterns_to_match = ["/*"]
      }
    }
  }
}

resource "azurerm_cdn_frontdoor_custom_domain" "fd-custom-domain" {
  count                    = var.education_custom_domain == "" ? 0 : 1
  name                     = "${local.prefix}-fd-custom-domain"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  host_name                = var.education_custom_domain

  tls {
    certificate_type = "ManagedCertificate"
  }
}

resource "azurerm_cdn_frontdoor_custom_domain_association" "web-app-custom-domain" {
  count                          = var.education_custom_domain == "" ? 0 : 1
  cdn_frontdoor_custom_domain_id = azurerm_cdn_frontdoor_custom_domain.fd-custom-domain[0].id
  cdn_frontdoor_route_ids        = [azurerm_cdn_frontdoor_route.frontdoor-web-route.id]
}

resource "azurerm_cdn_frontdoor_custom_domain" "fd-service-custom-domain" {
  count                    = var.service_custom_domain == "" ? 0 : 1
  name                     = "${local.prefix}-fd-service-custom-domain"
  cdn_frontdoor_profile_id = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  host_name                = var.service_custom_domain
  dns_zone_id              = try(data.azurerm_dns_zone.service-zone[0].id, null)

  tls {
    certificate_type = "ManagedCertificate"
  }
}

resource "azurerm_cdn_frontdoor_custom_domain_association" "web-app-service-custom-domain" {
  count                          = var.service_custom_domain == "" ? 0 : 1
  cdn_frontdoor_custom_domain_id = azurerm_cdn_frontdoor_custom_domain.fd-service-custom-domain[0].id
  cdn_frontdoor_route_ids        = [azurerm_cdn_frontdoor_route.frontdoor-web-route.id]
}

resource "azurerm_monitor_diagnostic_setting" "frontdoor_logging" {
  name                       = "${var.environment_prefix}-frontdoor-to-log-analytics"
  target_resource_id         = azurerm_cdn_frontdoor_profile.frontdoor-web-profile.id
  log_analytics_workspace_id = azurerm_log_analytics_workspace.log-analytics-workspace.id

  enabled_log {
    category = "FrontDoorAccessLog"
  }

  enabled_log {
    category = "FrontDoorWebApplicationFirewallLog"
  }

  enabled_metric {
    category = "AllMetrics"
  }
}
