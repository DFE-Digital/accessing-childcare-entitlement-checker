---
title: ZAP Scanning Report
layout: sub-navigation
sectionKey: Reference
eleventyNavigation:
  parent: Reference
  key: Scanning Report
order: 99
---

## Summary of Alerts

| Risk Level | Number of Alerts |
| --- | --- |
| High | 0 |
| Medium | 0 |
| Low | 0 |
| Informational | 3 |




## Insights

| Level | Reason | Site | Description | Statistic |
| --- | --- | --- | --- | --- |
| Low | Warning |  | ZAP errors logged - see the zap.log file for details | 1    |
| Low | Warning |  | ZAP warnings logged - see the zap.log file for details | 8    |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of responses with status code 2xx | 61 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of responses with status code 3xx | 2 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of responses with status code 4xx | 35 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type application/json | 3 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type image/png | 3 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type image/svg+xml | 7 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type image/x-icon | 3 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type text/css | 7 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type text/html | 38 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type text/javascript | 11 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with content type text/plain | 3 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with method GET | 80 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of endpoints with method POST | 19 % |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Count of total endpoints | 26    |
| Info | Informational | https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net | Percentage of slow responses | 46 % |







## Alerts

| Name | Risk Level | Number of Instances |
| --- | --- | --- |
| Re-examine Cache-control Directives | Informational | 1 |
| User Agent Fuzzer | Informational | Systemic |
| User Controllable HTML Element Attribute (Potential XSS) | Informational | 1 |
| Modern Web Application | 				False Positives: | 2 |
| Private IP Disclosure | 				False Positives: | 1 |
| Session Management Response Identified | 				False Positives: | 3 |
| Timestamp Disclosure - Unix | 				False Positives: | 1 |




## Alert Detail



### [ Re-examine Cache-control Directives ](https://www.zaproxy.org/docs/alerts/10015/)



##### Informational (Low)

### Description

The cache-control header has not been set properly or is missing, allowing the browser and proxies to cache content. For static assets like css, js, or image files this might be intended, however, the resources should be reviewed to ensure that no sensitive content will be cached.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/manifest.json%3Fv=6.4.0
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/manifest.json (v)`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `cache-control: public, max-age=31536000, immutable`
  * Other Info: ``


Instances: 1

### Solution

For secure content, ensure the cache-control HTTP header is set with "no-cache, no-store, must-revalidate". If an asset should be cached consider setting the directives "public, max-age, immutable".

### Reference


* [ https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching ](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching)
* [ https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control ](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control)
* [ https://grayduck.mn/2021/09/13/cache-control-recommendations/ ](https://grayduck.mn/2021/09/13/cache-control-recommendations/)


#### CWE Id: [ 525 ](https://cwe.mitre.org/data/definitions/525.html)


#### WASC Id: 13

#### Source ID: 3

### [ User Agent Fuzzer ](https://www.zaproxy.org/docs/alerts/10104/)



##### Informational (Medium)

### Description

Check for differences in response based on fuzzed User Agent (eg. mobile sites, access as a Search Engine Crawler). Compares the response statuscode and the hashcode of the response body with the original response.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets`
  * Method: `GET`
  * Parameter: `Header User-Agent`
  * Attack: `Mozilla/4.0 (compatible; MSIE 7.0; Windows NT 6.0)`
  * Evidence: ``
  * Other Info: ``
* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets`
  * Method: `GET`
  * Parameter: `Header User-Agent`
  * Attack: `Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1)`
  * Evidence: ``
  * Other Info: ``
* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/images
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/images`
  * Method: `GET`
  * Parameter: `Header User-Agent`
  * Attack: `Mozilla/4.0 (compatible; MSIE 8.0; Windows NT 6.1)`
  * Evidence: ``
  * Other Info: ``

Instances: Systemic


### Solution



### Reference


* [ https://owasp.org/www-project-web-security-testing-guide/ ](https://owasp.org/www-project-web-security-testing-guide/)



#### Source ID: 1

### [ User Controllable HTML Element Attribute (Potential XSS) ](https://www.zaproxy.org/docs/alerts/10031/)



##### Informational (Low)

### Description

This check looks at user-supplied input in query string parameters and POST data to identify where certain HTML attribute values might be controlled. This provides hot-spot detection for XSS (cross-site scripting) that will require further review by a security analyst to determine exploitability.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/cookies%3FhasSetCookies=True
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/cookies (hasSetCookies)`
  * Method: `GET`
  * Parameter: `hasSetCookies`
  * Attack: ``
  * Evidence: ``
  * Other Info: `User-controlled HTML attribute values were found. Try injecting special characters to see if XSS might be possible. The page at the following URL:

https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/cookies?hasSetCookies=True

appears to include user input in:
a(n) [input] tag [value] attribute

The user input found was:
hasSetCookies=True

The user-controlled value was:
true`


Instances: 1

### Solution

Validate all input and sanitize output it before writing to any HTML attributes.

### Reference


* [ https://cheatsheetseries.owasp.org/cheatsheets/Input_Validation_Cheat_Sheet.html ](https://cheatsheetseries.owasp.org/cheatsheets/Input_Validation_Cheat_Sheet.html)


#### CWE Id: [ 20 ](https://cwe.mitre.org/data/definitions/20.html)


#### WASC Id: 20

#### Source ID: 3

### [ Modern Web Application ](https://www.zaproxy.org/docs/alerts/10109/)



##### 				False Positives: (False Positive)

### Description

The application appears to be a modern web application. If you need to explore it automatically then the Client Spider may well be more effective than the standard one.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/children/8b26ebee-de98-426b-984d-42551b007f5f/childs-date-of-birth
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/children/8b26ebee-de98-426b-984d-42551b007f5f/childs-date-of-birth`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `<noscript>
        <iframe src="https://www.googletagmanager.com/ns.html?id=GTM-WL23V6NM"
                title="Google Tag Manager"
                height="0"
                width="0"
                style="display:none;visibility:hidden">
        </iframe>
    </noscript>`
  * Other Info: `A noScript tag has been found, which is an indication that the application works differently with JavaScript enabled compared to when it is not.`
* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/children/add-child-details/8b26ebee-de98-426b-984d-42551b007f5f
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/children/add-child-details/8b26ebee-de98-426b-984d-42551b007f5f`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `<noscript>
        <iframe src="https://www.googletagmanager.com/ns.html?id=GTM-WL23V6NM"
                title="Google Tag Manager"
                height="0"
                width="0"
                style="display:none;visibility:hidden">
        </iframe>
    </noscript>`
  * Other Info: `A noScript tag has been found, which is an indication that the application works differently with JavaScript enabled compared to when it is not.`


Instances: 2

### Solution

This is an informational alert and so no changes are required.

### Reference




#### Source ID: 3

### [ Private IP Disclosure ](https://www.zaproxy.org/docs/alerts/2/)



##### 				False Positives: (False Positive)

### Description

A private IP (such as 10.x.x.x, 172.x.x.x, 192.168.x.x) or an Amazon EC2 private hostname (for example, ip-10-0-56-78) has been found in the HTTP response body. This information might be helpful for further attacks targeting internal systems.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/images/favicon.svg%3Fv=6.4.0
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/assets/images/favicon.svg (v)`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `10.02.68.86`
  * Other Info: `10.02.68.86
`


Instances: 1

### Solution

Remove the private IP address from the HTTP response body. For comments, use JSP/ASP/PHP comment instead of HTML/JavaScript comment which can be seen by client browsers.

### Reference


* [ https://datatracker.ietf.org/doc/html/rfc1918 ](https://datatracker.ietf.org/doc/html/rfc1918)


#### CWE Id: [ 497 ](https://cwe.mitre.org/data/definitions/497.html)


#### WASC Id: 13

#### Source ID: 3

### [ Session Management Response Identified ](https://www.zaproxy.org/docs/alerts/10112/)



##### 				False Positives: (False Positive)

### Description

The given response has been identified as containing a session management token. The 'Other Info' field contains a set of header tokens that can be used in the Header Based Session Management Method. If the request is in a context which has a Session Management Method set to "Auto-Detect" then this rule will change the session management to use the tokens identified.

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/`
  * Method: `GET`
  * Parameter: `.AspNetCore.Antiforgery.RtGCWVXC8-4`
  * Attack: ``
  * Evidence: `.AspNetCore.Antiforgery.RtGCWVXC8-4`
  * Other Info: `cookie:.AspNetCore.Antiforgery.RtGCWVXC8-4`
* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/`
  * Method: `GET`
  * Parameter: `.AspNetCore.Session`
  * Attack: ``
  * Evidence: `.AspNetCore.Session`
  * Other Info: `cookie:.AspNetCore.Session`
* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/sitemap.xml
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/sitemap.xml`
  * Method: `GET`
  * Parameter: `.AspNetCore.Antiforgery.RtGCWVXC8-4`
  * Attack: ``
  * Evidence: `.AspNetCore.Antiforgery.RtGCWVXC8-4`
  * Other Info: `cookie:.AspNetCore.Antiforgery.RtGCWVXC8-4`


Instances: 3

### Solution

This is an informational alert rather than a vulnerability and so there is nothing to fix.

### Reference


* [ https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/ ](https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/)



#### Source ID: 3

### [ Timestamp Disclosure - Unix ](https://www.zaproxy.org/docs/alerts/10096/)



##### 				False Positives: (False Positive)

### Description

A timestamp was disclosed by the application/web server. - Unix

* URL: https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/govuk-frontend.min.css%3Fv=6.4.0
  * Node Name: `https://s279t01-web-fd-endpoint-hxg0g6g7fvgudvcx.a02.azurefd.net/govuk-frontend.min.css (v)`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `1904761905`
  * Other Info: `1904761905, which evaluates to: 2030-05-11 20:31:45.`


Instances: 1

### Solution

Manually confirm that the timestamp data is not sensitive, and that the data cannot be aggregated to disclose exploitable patterns.

### Reference


* [ https://cwe.mitre.org/data/definitions/200.html ](https://cwe.mitre.org/data/definitions/200.html)


#### CWE Id: [ 497 ](https://cwe.mitre.org/data/definitions/497.html)


#### WASC Id: 13

#### Source ID: 3


