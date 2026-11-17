
window.ndviMap = (() => {
    let map;
    let pontos = [];
    let marcadores = [];
    let poligono;
    let linha;
    let desenhando = false;

    function init(elementId) {
        if (map) {
            map.invalidateSize();
            return;
        }

        map = L.map(elementId).setView([-5.0, -42.0], 8);

        // Imagens de satélite
        L.tileLayer(
            "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
            {
                maxZoom: 25,
                attribution: "Imagery © Esri, Maxar, Earthstar Geographics"
            }
        ).addTo(map);

        map.on("click", e => {
            if (!desenhando) return;

            pontos.push([e.latlng.lat, e.latlng.lng]);

            const marcador = L.circleMarker(e.latlng, {
                radius: 5,
                color: "#176b35",
                fillColor: "#36a852",
                fillOpacity: 1
            }).addTo(map);

            marcadores.push(marcador);

            if (linha) map.removeLayer(linha);

            linha = L.polyline(pontos, {
                color: "#198754",
                weight: 3
            }).addTo(map);
        });
    }

    async function pesquisar(localizacao) {
        if (!localizacao || !localizacao.trim()) {
            throw new Error("Digite uma cidade ou localização.");
        }

        const url = new URL("https://nominatim.openstreetmap.org/search");
        url.searchParams.set("q", localizacao);
        url.searchParams.set("format", "jsonv2");
        url.searchParams.set("limit", "1");

        const resposta = await fetch(url);

        if (!resposta.ok) {
            throw new Error("Não foi possível pesquisar a localização.");
        }

        const resultados = await resposta.json();

        if (!resultados.length) {
            throw new Error("Localização não encontrada.");
        }

        const local = resultados[0];

        map.setView([Number(local.lat), Number(local.lon)], 15);

        L.marker([Number(local.lat), Number(local.lon)])
            .addTo(map)
            .bindPopup(local.display_name)
            .openPopup();

        return {
            nome: local.display_name,
            latitude: Number(local.lat),
            longitude: Number(local.lon)
        };
    }

    function iniciarDesenho() {
        limparArea();
        desenhando = true;
    }

    function finalizarDesenho() {
        desenhando = false;

        if (pontos.length < 3) {
            throw new Error("Marque pelo menos três pontos no mapa.");
        }

        if (linha) map.removeLayer(linha);

        if (poligono) map.removeLayer(poligono);

        poligono = L.polygon(pontos, {
            color: "#176b35",
            fillColor: "#36a852",
            fillOpacity: 0.25
        }).addTo(map);

        map.fitBounds(poligono.getBounds());

        return pontos.map(p => ({
            latitude: p[0],
            longitude: p[1]
        }));
    }

    function obterPontos() {
        return pontos.map(p => ({
            latitude: p[0],
            longitude: p[1]
        }));
    }

    function obterPoligono() {
        if (!poligono || pontos.length < 3) return [];

        return pontos.map(p => ({
            latitude: p[0],
            longitude: p[1]
        }));
    }

    function contarPontos() {
        return pontos.length;
    }

    function calcularMedidas() {
        if (pontos.length < 3) {
            throw new Error("Marque pelo menos três pontos no mapa.");
        }

        if (!poligono) {
            poligono = L.polygon(pontos, {
                color: "#176b35",
                fillColor: "#36a852",
                fillOpacity: 0.25
            }).addTo(map);
        }

        // Área geodésica em metros quadrados, usando a geometria do Leaflet.
        const areaMetros2 = L.GeometryUtil
            ? L.GeometryUtil.geodesicArea(poligono.getLatLngs()[0])
            : calcularAreaGeodesica(poligono.getLatLngs()[0]);

        const perimetroMetros = calcularPerimetro(poligono.getLatLngs()[0]);

        return {
            areaHectares: areaMetros2 / 10000,
            areaKm2: areaMetros2 / 1000000,
            perimetroMetros: perimetroMetros,
            perimetroKm: perimetroMetros / 1000
        };
    }

    function calcularAreaGeodesica(latlngs) {
        const raio = 6378137;
        let soma = 0;

        for (let i = 0; i < latlngs.length; i++) {
            const atual = latlngs[i];
            const proximo = latlngs[(i + 1) % latlngs.length];

            const lat1 = atual.lat * Math.PI / 180;
            const lat2 = proximo.lat * Math.PI / 180;
            const lon1 = atual.lng * Math.PI / 180;
            const lon2 = proximo.lng * Math.PI / 180;

            soma += (lon2 - lon1) *
                (2 + Math.sin(lat1) + Math.sin(lat2));
        }

        return Math.abs(soma * raio * raio / 2);
    }

    function calcularPerimetro(latlngs) {
        let total = 0;

        for (let i = 0; i < latlngs.length; i++) {
            const atual = latlngs[i];
            const proximo = latlngs[(i + 1) % latlngs.length];

            total += L.latLng(atual).distanceTo(L.latLng(proximo));
        }

        return total;
    }


    function limparArea() {
        desenhando = false;
        pontos = [];

        marcadores.forEach(m => map.removeLayer(m));
        marcadores = [];

        if (linha) map.removeLayer(linha);
        if (poligono) map.removeLayer(poligono);

        linha = null;
        poligono = null;
    }


    function desfazerPonto() {
        if (pontos.length === 0) {
            return [];
        }

        // Remove o último vértice.
        pontos.pop();

        // Remove o marcador correspondente.
        const marcador = marcadores.pop();

        if (marcador) {
            map.removeLayer(marcador);
        }

        // Atualiza a linha do desenho.
        if (linha) {
            map.removeLayer(linha);
            linha = null;
        }

        if (pontos.length >= 2) {
            linha = L.polyline(pontos, {
                color: "#198754",
                weight: 3
            }).addTo(map);
        }

        // Atualiza ou remove o polígono.
        if (poligono) {
            map.removeLayer(poligono);
            poligono = null;
        }

        return pontos.map(p => ({
            latitude: p[0],
            longitude: p[1]
        }));
    }



    document.addEventListener("keydown", function (e) {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "z") {
            // Evita desfazer ações do navegador ou de campos de texto.
            if (e.target.matches("input, textarea, select, [contenteditable='true']")) {
                return;
            }

            if (!desenhando || pontos.length === 0) {
                return;
            }

            e.preventDefault();
            desfazerPonto();
        }
    });



    return {
        init,
        pesquisar,
        iniciarDesenho,
        finalizarDesenho,
        calcularMedidas,
        obterPoligono,
        obterPontos,
        contarPontos,
        desfazerPonto,
        limparArea
    };

})();
