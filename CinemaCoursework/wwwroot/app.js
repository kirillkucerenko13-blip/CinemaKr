const messageEl = document.getElementById("message");

function showMessage(text, isError = false) {
    messageEl.textContent = text;
    messageEl.style.color = isError ? "#f87171" : "#34d399";
}

async function loadMoviesAndHalls() {
    const [moviesRes, hallsRes] = await Promise.all([
        fetch("/api/movies"),
        fetch("/api/halls")
    ]);
    const movies = await moviesRes.json();
    const halls = await hallsRes.json();

    const movieSelect = document.getElementById("screeningMovie");
    movieSelect.innerHTML = movies.map(m =>
        `<option value="${m.id}">${m.title} (${m.genre}, ${m.durationMinutes} хв)</option>`
    ).join("");

    const hallSelect = document.getElementById("screeningHall");
    hallSelect.innerHTML = halls.map(h =>
        `<option value="${h.id}">${h.name} — ${h.totalSeats} місць</option>`
    ).join("");
}

async function loadScreenings(search = "") {
    const url = search ? `/api/screenings?search=${encodeURIComponent(search)}` : "/api/screenings";
    const res = await fetch(url);
    const screenings = await res.json();

    const listEl = document.getElementById("screeningsList");
    const ticketScreeningSelect = document.getElementById("ticketScreening");

    if (screenings.length === 0) {
        listEl.innerHTML = "<p>Сеансів не знайдено.</p>";
    } else {
        listEl.innerHTML = screenings.map(s => {
            const freeSeats = s.totalSeats - s.occupiedSeats.length;
            const dt = new Date(s.startTime).toLocaleString("uk-UA");
            return `
                <div class="card">
                    <h3>${s.movieTitle}</h3>
                    <p><strong>Жанр:</strong> ${s.genre}</p>
                    <p><strong>Зал:</strong> ${s.hallName}</p>
                    <p><strong>Початок:</strong> ${dt}</p>
                    <p><strong>Ціна:</strong> ${s.price} грн</p>
                    <p><strong>Вільних місць:</strong> ${freeSeats} / ${s.totalSeats}</p>
                </div>
            `;
        }).join("");
    }

    ticketScreeningSelect.innerHTML = screenings.map(s => {
        const dt = new Date(s.startTime).toLocaleString("uk-UA");
        return `<option value="${s.id}">#${s.id} ${s.movieTitle} (${s.hallName}, ${dt})</option>`;
    }).join("");
}

async function loadTickets() {
    const res = await fetch("/api/tickets");
    const tickets = await res.json();
    const tbody = document.getElementById("ticketsTableBody");

    tbody.innerHTML = tickets.map(t => `
        <tr>
            <td>${t.id}</td>
            <td>${t.movieTitle}</td>
            <td>${t.hallName}</td>
            <td>${new Date(t.startTime).toLocaleString("uk-UA")}</td>
            <td>${t.seatNumber}</td>
            <td>${t.customerName}</td>
            <td>${t.price} грн</td>
            <td><button class="danger" onclick="deleteTicket(${t.id})">Скасувати</button></td>
        </tr>
    `).join("");
}

async function deleteTicket(id) {
    await fetch(`/api/tickets/${id}`, { method: "DELETE" });
    showMessage("Квиток скасовано.");
    await Promise.all([loadScreenings(), loadTickets()]);
}

document.getElementById("movieForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const body = {
        title: document.getElementById("movieTitle").value,
        genre: document.getElementById("movieGenre").value,
        durationMinutes: Number(document.getElementById("movieDuration").value),
        ageRating: Number(document.getElementById("movieRating").value)
    };

    const res = await fetch("/api/movies", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });

    if (res.ok) {
        e.target.reset();
        showMessage("Фільм додано до бази даних.");
        await loadMoviesAndHalls();
    } else {
        showMessage(await res.text(), true);
    }
});

document.getElementById("screeningForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const body = {
        movieId: Number(document.getElementById("screeningMovie").value),
        hallId: Number(document.getElementById("screeningHall").value),
        startTime: document.getElementById("screeningTime").value,
        price: Number(document.getElementById("screeningPrice").value)
    };

    const res = await fetch("/api/screenings", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });

    if (res.ok) {
        showMessage("Сеанс створено.");
        await loadScreenings();
    } else {
        showMessage(await res.text(), true);
    }
});

document.getElementById("ticketForm").addEventListener("submit", async (e) => {
    e.preventDefault();
    const body = {
        screeningId: Number(document.getElementById("ticketScreening").value),
        customerName: document.getElementById("customerName").value,
        seatNumber: Number(document.getElementById("seatNumber").value)
    };

    const res = await fetch("/api/tickets", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });

    if (res.ok) {
        document.getElementById("customerName").value = "";
        document.getElementById("seatNumber").value = "";
        showMessage("Квиток успішно оформлено!");
        await Promise.all([loadScreenings(), loadTickets()]);
    } else {
        showMessage(await res.text(), true);
    }
});

document.getElementById("searchBtn").addEventListener("click", () => {
    loadScreenings(document.getElementById("searchInput").value);
});

document.getElementById("resetSearchBtn").addEventListener("click", () => {
    document.getElementById("searchInput").value = "";
    loadScreenings();
});

// Старт
(async function init() {
    await loadMoviesAndHalls();
    await Promise.all([loadScreenings(), loadTickets()]);
})();