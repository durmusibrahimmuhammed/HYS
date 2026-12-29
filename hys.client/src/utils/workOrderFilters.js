function normalized(value) {
    return String(value ?? '').trim().toLocaleLowerCase('tr-TR');
}

function matchesSelected(selected, actual) {
    return !selected || normalized(selected) === normalized(actual);
}

export function filterWorkOrders(orders, filters = {}) {
    const search = normalized(filters.search);

    return orders.filter((order) => {
        const asset = order.asset || {};
        const requestedDate = order.requestedAtUtc ? String(order.requestedAtUtc).slice(0, 10) : '';
        const matchesSearch = !search || [
            order.number,
            order.title,
            order.description,
            asset.code,
            asset.name,
            asset.category,
            asset.brand,
            asset.model,
            asset.plateNumber,
            asset.engineNumber,
            asset.chassisNumber,
            order.status?.name,
            order.priority?.name,
            order.type?.name,
            order.workType?.name,
            order.waitingReason?.name,
        ].some((value) => normalized(value).includes(search));

        return matchesSearch &&
            matchesSelected(filters.statusId, order.statusId) &&
            matchesSelected(filters.typeId, order.typeId) &&
            matchesSelected(filters.workTypeId, order.workTypeId) &&
            matchesSelected(filters.priorityId, order.priorityId) &&
            matchesSelected(filters.assetCategory, asset.category) &&
            matchesSelected(filters.assetBrand, asset.brand) &&
            matchesSelected(filters.assetModel, asset.model) &&
            (!filters.requestedFrom || (requestedDate && requestedDate >= filters.requestedFrom)) &&
            (!filters.requestedTo || (requestedDate && requestedDate <= filters.requestedTo));
    });
}
