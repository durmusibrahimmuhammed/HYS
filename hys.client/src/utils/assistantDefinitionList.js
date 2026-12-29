export const prioritizeCreatedRecord = (rows, createdId) => {
    const createdIndex = rows.findIndex((row) => String(row.id) === String(createdId));
    return createdIndex < 0 ? rows : [rows[createdIndex], ...rows.filter((_, index) => index !== createdIndex)];
};
