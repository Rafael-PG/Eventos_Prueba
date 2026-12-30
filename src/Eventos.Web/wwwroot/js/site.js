(function () {
    const evento = document.getElementById("Entrada_EventoId");
    const cantidad = document.getElementById("Entrada_Cantidad");

    if (!evento || !cantidad) {
        return;
    }

    const resumenVacio = document.getElementById("resumenVacio");
    const resumenContenido = document.getElementById("resumenContenido");
    const resumenTotalBloque = document.getElementById("resumenTotalBloque");

    const campos = {
        nombre: document.getElementById("resumenEvento"),
        fecha: document.getElementById("resumenFecha"),
        precio: document.getElementById("resumenPrecio"),
        disponibles: document.getElementById("resumenDisponibles"),
        cantidad: document.getElementById("resumenCantidad"),
        total: document.getElementById("resumenTotal")
    };

    function actualizarResumen() {
        const opcion = evento.options[evento.selectedIndex];
        const eventoId = Number(evento.value);
        const precio = opcion ? Number(opcion.dataset.precio || 0) : 0;
        const entradas = Math.max(0, Number(cantidad.value) || 0);

        if (!eventoId || !opcion) {
            resumenVacio.hidden = false;
            resumenContenido.hidden = true;
            resumenTotalBloque.hidden = true;
            return;
        }

        resumenVacio.hidden = true;
        resumenContenido.hidden = false;
        resumenTotalBloque.hidden = false;

        campos.nombre.textContent = opcion.dataset.nombre || "";
        campos.fecha.textContent = opcion.dataset.fecha || "";
        campos.precio.textContent = precio.toFixed(2);
        campos.disponibles.textContent = opcion.dataset.disponibles || "0";
        campos.cantidad.textContent = entradas;
        campos.total.textContent = (precio * entradas).toFixed(2);
    }

    evento.addEventListener("change", actualizarResumen);
    cantidad.addEventListener("input", actualizarResumen);

    actualizarResumen();
})();
