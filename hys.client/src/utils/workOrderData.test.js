import test from 'node:test';
import assert from 'node:assert/strict';
import { fetchWorkOrderData } from './workOrderData.js';

function response(data, ok = true) {
    return { ok, json: async () => data };
}

test('work order and lookup data load when the optional stock policy request fails', async () => {
    const calls = [];
    const apiFetch = async (url) => {
        calls.push(url);
        if (url.endsWith('/material-issue-policy')) return response(null, false);
        if (url.endsWith('/lookups')) return response({ definitions: [{ kind: 'status' }], assets: [] });
        return response([{ id: 1 }]);
    };

    const result = await fetchWorkOrderData(apiFetch, '/api/work-orders', async () => 'Policy unavailable', true);

    assert.deepEqual(result.orders, [{ id: 1 }]);
    assert.deepEqual(result.lookups.definitions, [{ kind: 'status' }]);
    assert.equal(result.materialIssuePolicy, null);
    assert.equal(result.policyError, 'Policy unavailable');
    assert.equal(calls.length, 3);
});

test('work order readers do not request the stock policy', async () => {
    const calls = [];
    const apiFetch = async (url) => {
        calls.push(url);
        return url.endsWith('/lookups')
            ? response({ definitions: [], assets: [] })
            : response([]);
    };

    const result = await fetchWorkOrderData(apiFetch, '/api/work-orders', async () => 'unexpected', false);

    assert.deepEqual(calls, ['/api/work-orders', '/api/work-orders/lookups']);
    assert.equal(result.policyError, '');
});

test('required lookup failures still fail work order loading', async () => {
    const apiFetch = async (url) => url.endsWith('/lookups')
        ? response(null, false)
        : response([]);

    await assert.rejects(
        fetchWorkOrderData(apiFetch, '/api/work-orders', async () => 'Lookup unavailable', false),
        /Lookup unavailable/
    );
});
