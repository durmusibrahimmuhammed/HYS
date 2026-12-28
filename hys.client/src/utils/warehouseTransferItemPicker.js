export const WAREHOUSE_ITEM_PAGE_SIZE = 20;

export function buildWarehouseItemSearchUrl(baseUrl, { warehouseId, search, page, pageSize = WAREHOUSE_ITEM_PAGE_SIZE }) {
    const url = new URL(baseUrl);
    url.searchParams.set('warehouseId', warehouseId);
    url.searchParams.set('search', search.trim());
    url.searchParams.set('page', page);
    url.searchParams.set('pageSize', pageSize);
    return url.toString();
}

export function createWarehouseTransferItemSelection(item) {
    return {
        itemId: String(item.id),
        item: {
            ...item,
            id: Number(item.id),
        },
    };
}
