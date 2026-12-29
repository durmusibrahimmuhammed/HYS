import ListToolbarPortal from './ListToolbarPortal';

export default function ListToolbarCount({ children }) {
    return (
        <ListToolbarPortal>
            <span className="hys-table-count">{children}</span>
        </ListToolbarPortal>
    );
}
