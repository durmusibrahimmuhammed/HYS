import { createPortal } from 'react-dom';
import { useEffect, useRef, useState } from 'react';

export default function ListToolbarPortal({ children, enabled = true }) {
    const originRef = useRef(null);
    const [toolbar, setToolbar] = useState(null);

    useEffect(() => {
        if (!enabled) return undefined;
        const page = originRef.current?.closest('.hys-screen-frame');
        if (!page) return undefined;
        const syncToolbar = () => {
            const nextToolbar = page.querySelector('.hys-table-actions');
            setToolbar((current) => current === nextToolbar ? current : nextToolbar);
        };
        syncToolbar();
        const observer = new MutationObserver(syncToolbar);
        observer.observe(page, { childList: true, subtree: true });
        return () => observer.disconnect();
    }, [enabled]);

    if (!enabled) return children;
    const content = <span style={{ display: 'contents' }}>{children}</span>;
    return toolbar
        ? createPortal(content, toolbar)
        : <span ref={originRef} style={{ display: 'contents' }}>{children}</span>;
}
