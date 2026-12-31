export async function fetchWorkOrderData(apiFetch, apiUrl, getErrorMessage, includePolicy) {
    const policyPromise = includePolicy
        ? apiFetch(`${apiUrl}/material-issue-policy`)
            .then(async (response) => {
                if (!response.ok) {
                    throw new Error(await getErrorMessage(response, 'Stok düşüm ayarı yüklenemedi.'));
                }
                return { materialIssuePolicy: await response.json(), policyError: '' };
            })
            .catch((error) => ({
                materialIssuePolicy: null,
                policyError: error instanceof Error ? error.message : String(error),
            }))
        : Promise.resolve({ materialIssuePolicy: null, policyError: '' });

    const [ordersResponse, lookupsResponse, policyResult] = await Promise.all([
        apiFetch(apiUrl),
        apiFetch(`${apiUrl}/lookups`),
        policyPromise,
    ]);
    if (!ordersResponse.ok) throw new Error(await getErrorMessage(ordersResponse, 'İş emirleri yüklenemedi.'));
    if (!lookupsResponse.ok) throw new Error(await getErrorMessage(lookupsResponse, 'İş emri seçim listeleri yüklenemedi.'));

    const [orders, lookups] = await Promise.all([ordersResponse.json(), lookupsResponse.json()]);
    return { orders, lookups, ...policyResult };
}
