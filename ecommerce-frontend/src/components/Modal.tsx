import { useEffect, useRef, type CSSProperties, type ReactNode, type KeyboardEvent } from 'react';
import { createPortal } from 'react-dom';

interface ModalProps {
    title: string;
    onClose: () => void;
    children: ReactNode;
    style?: CSSProperties;
}

export default function Modal({ title, onClose, children, style }: ModalProps) {
    const dialog = useRef<HTMLDivElement>(null);
    useEffect(() => {
        const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
        const overflow = document.body.style.overflow;
        document.body.style.overflow = 'hidden';
        const root = document.getElementById('root');
        const wasInert = root?.inert ?? false;
        if (root) root.inert = true;
        const first = dialog.current?.querySelector<HTMLElement>('input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled]), a[href]');
        (first ?? dialog.current)?.focus();
        return () => {
            document.body.style.overflow = overflow;
            if (root) root.inert = wasInert;
            opener?.focus();
        };
    }, []);

    const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
        if (event.key === 'Escape') { event.preventDefault(); onClose(); return; }
        if (event.key !== 'Tab') return;
        const controls = Array.from(dialog.current?.querySelectorAll<HTMLElement>('input:not([disabled]), select:not([disabled]), textarea:not([disabled]), button:not([disabled]), a[href], [tabindex="0"]') ?? []);
        const first = controls[0], last = controls[controls.length - 1];
        if (!first) { event.preventDefault(); return; }
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
    };

    return createPortal(
        <div className="modal-overlay" onClick={onClose}>
            <div ref={dialog} className="modal" role="dialog" aria-modal="true" aria-label={title} tabIndex={-1} style={style} onKeyDown={handleKeyDown} onClick={(event) => event.stopPropagation()}>
                {children}
            </div>
        </div>,
        document.body,
    );
}
