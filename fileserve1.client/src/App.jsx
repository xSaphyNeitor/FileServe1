import { memo, useDeferredValue, useEffect, useMemo, useRef, useState } from 'react';
import './App.css';

function formatearTamano(bytes) {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function icono(nombre) {
    const ext = nombre.split('.').pop().toLowerCase();
    if (['jpg', 'jpeg', 'png', 'gif', 'webp', 'svg'].includes(ext)) return '🖼️';
    if (ext === 'pdf') return '📕';
    if (['doc', 'docx', 'txt'].includes(ext)) return '📄';
    if (['xls', 'xlsx', 'csv'].includes(ext)) return '📊';
    if (['zip', 'rar', '7z'].includes(ext)) return '🗜️';
    if (['mp3', 'wav'].includes(ext)) return '🎵';
    if (['mp4', 'avi', 'mkv'].includes(ext)) return '🎬';
    return '📁';
}

// Se crea una sola vez: construir un formateador por fila es costoso.
const formatoFecha = new Intl.DateTimeFormat('es-DO', {
    dateStyle: 'medium',
    timeStyle: 'short',
});

function formatearFecha(texto) {
    if (!texto) return '';
    const iso = texto.endsWith('Z') ? texto : texto + 'Z';
    return formatoFecha.format(new Date(iso));
}

// memo: una fila solo se vuelve a dibujar si cambian sus datos,
// no cada vez que se escribe en el buscador o aparece un aviso.
const Fila = memo(function Fila({ a }) {
    return (
        <li className="fila">
            <span className="fila-icono">{icono(a.nombre)}</span>
            <div className="fila-info">
                <span className="fila-nombre">{a.nombre}</span>
                <span className="fila-detalle">
                    {formatearTamano(a.tamano)}
                    {a.fechaSubida && ` · ${formatearFecha(a.fechaSubida)}`}
                </span>
            </div>
            <a
                className="boton"
                href={`/api/archivos/${a.id}/descargar`}
                aria-label={`Descargar ${a.nombre}`}
            >
                Descargar
            </a>
        </li>
    );
});

export default function App() {
    const [archivos, setArchivos] = useState([]);
    const [cargando, setCargando] = useState(true);
    const [subiendo, setSubiendo] = useState(false);
    const [arrastrando, setArrastrando] = useState(false);
    const [busqueda, setBusqueda] = useState('');
    const [mensaje, setMensaje] = useState(null);
    const inputRef = useRef(null);

    // El filtrado usa una versión "diferida" del texto: escribir en el
    // buscador sigue siendo fluido aunque la lista sea muy larga.
    const busquedaDiferida = useDeferredValue(busqueda);

    function avisar(tipo, texto) {
        setMensaje({ tipo, texto });
        setTimeout(() => setMensaje(null), 4000);
    }

    async function cargar() {
        try {
            const r = await fetch('/api/archivos');
            setArchivos(r.ok ? await r.json() : []);
        } catch {
            setArchivos([]);
        } finally {
            setCargando(false);
        }
    }

    useEffect(() => {
        void cargar();
    }, []);

    async function subir(archivo) {
        if (!archivo) return;
        if (archivo.size > 10_000_000) {
            return avisar('error', 'El archivo supera el máximo de 10 MB');
        }

        const datos = new FormData();
        datos.append('archivo', archivo);

        setSubiendo(true);
        try {
            const r = await fetch('/api/archivos', { method: 'POST', body: datos });
            if (!r.ok) throw new Error();
            avisar('ok', `"${archivo.name}" se subió correctamente`);
            await cargar();
        } catch {
            avisar('error', 'No se pudo subir el archivo');
        } finally {
            setSubiendo(false);
            if (inputRef.current) inputRef.current.value = '';
        }
    }

    function soltar(e) {
        e.preventDefault();
        setArrastrando(false);
        void subir(e.dataTransfer.files[0]);
    }

    // useMemo: el filtro solo se recalcula si cambian los archivos o el texto.
    const visibles = useMemo(() => {
        const texto = busquedaDiferida.toLowerCase();
        return archivos.filter(a => a.nombre.toLowerCase().includes(texto));
    }, [archivos, busquedaDiferida]);

    return (
        <main className="app">
            <header className="cabecera">
                <h1>📂 FileServe</h1>
                <p>Sube y descarga tus archivos de forma sencilla</p>
            </header>

            {mensaje && <div className={`aviso ${mensaje.tipo}`}>{mensaje.texto}</div>}

            <div
                className={`zona ${arrastrando ? 'activa' : ''}`}
                role="button"
                tabIndex={0}
                onKeyDown={e => {
                    if (e.key === 'Enter' || e.key === ' ') {
                        e.preventDefault();
                        inputRef.current?.click();
                    }
                }}
                onDragOver={e => { e.preventDefault(); setArrastrando(true); }}
                onDragLeave={() => setArrastrando(false)}
                onDrop={soltar}
                onClick={() => inputRef.current?.click()}
            >
                <input
                    ref={inputRef}
                    type="file"
                    name="archivo"
                    hidden
                    onChange={e => { void subir(e.target.files[0]); }}
                />
                <div className="zona-icono">{subiendo ? '⏳' : '⬆️'}</div>
                <p className="zona-titulo">
                    {subiendo ? 'Subiendo...' : 'Arrastra un archivo aquí'}
                </p>
                <p className="zona-texto">o haz clic para elegirlo (máximo 10 MB)</p>
            </div>

            <section className="lista">
                <div className="lista-cabecera">
                    <h2>Archivos <span className="contador">{archivos.length}</span></h2>
                    <input
                        className="buscador"
                        type="search"
                        name="busqueda"
                        aria-label="Buscar archivos por nombre"
                        placeholder="Buscar por nombre..."
                        value={busqueda}
                        onChange={e => setBusqueda(e.target.value)}
                    />
                </div>

                {cargando ? (
                    <p className="vacio">Cargando...</p>
                ) : visibles.length === 0 ? (
                    <p className="vacio">
                        {archivos.length === 0
                            ? 'Aún no hay archivos. ¡Sube el primero!'
                            : 'No hay resultados para tu búsqueda.'}
                    </p>
                ) : (
                    <ul>
                        {visibles.map(a => (
                            <Fila key={a.id} a={a} />
                        ))}
                    </ul>
                )}
            </section>
        </main>
    );
}