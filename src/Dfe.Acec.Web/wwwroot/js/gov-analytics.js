// helpers
function pushGovModel(element, isImpression){

    // parse
    try {
        const attribute = element.getAttribute('data-govg4-event');
        console.log("bob")
        if (!attribute) return;

        const payload = JSON.parse(attribute);
        if(!payload) return;

        console.log(payload);
        // Impression events should ignore Click events
        if(isImpression && payload.event_name !== 'view_item_list') return;
        // Click events should ignore Impression events
        if(!isImpression && payload.event_name === 'view_item_list') return;

        // push to GA
        window['dataLayer'] = window['dataLayer'] || [];
        window['dataLayer'].push(payload);

        // push to clarity
        if(window['clarity'] && payload.action){
            window['clarity']("set", "gov_action", payload.action);
        }

    } catch (err) {
        const type = isImpression ? 'impression' : 'click';
        console.error(`[GovAnalytics] Failed to parse ${type} payload:`, err);
    }
}

document.addEventListener('DOMContentLoaded', function () {

    console.log("Dom Loaded!")
    // Impressions listener
    document.querySelectorAll('[data-govg4-event]').forEach(function (element) {
        console.log("impression found!")
        pushGovModel(element, true);
    });

    // Click Listener
    document.addEventListener('click', function (event) {
        const element = event.target.closest('[data-govg4-event]');
        if (!element) return;
        console.log("Element Clicked!")
        pushGovModel(element, false);

    });
});
