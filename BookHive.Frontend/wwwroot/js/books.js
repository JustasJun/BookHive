document.addEventListener('DOMContentLoaded', () => {
    const API_BASE_URL = (document.body.dataset.apiBaseUrl || 'http://localhost:5254').replace(/\/$/, '');

    const form = document.getElementById('searchForm');
    const resultsDiv = document.getElementById('results');

    const genreToggle = document.getElementById('genreDropdownToggle');
    const genreMenu = document.getElementById('genreDropdownMenu');
    const genreCount = document.getElementById('genreCount');

    genreToggle.addEventListener('click', () => {
        genreMenu.classList.toggle('open');
    });

    document.addEventListener('click', (e) => {
        if (!document.getElementById('genreDropdown').contains(e.target)) {
            genreMenu.classList.remove('open');
        }
    });

    document.querySelectorAll('.genre-checkbox').forEach(checkbox => {
        checkbox.addEventListener('change', updateGenreCount);
    });

    function updateGenreCount() {
        const checked = document.querySelectorAll('.genre-checkbox:checked').length;
        genreCount.textContent = checked > 0 ? `(${checked})` : '';
    }

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        await searchBooks();
    });

    async function searchBooks() {
        const query = document.getElementById('queryInput').value.trim();
        const checkedGenres = Array.from(
            document.querySelectorAll('.genre-checkbox:checked')
        ).map(checkbox => checkbox.value);
        const sortBy = document.getElementById('sortBySelect').value;

        if (!query) {
            resultsDiv.innerHTML = '<p>Enter a search term.</p>';
            return;
        }

        resultsDiv.innerHTML = '<p>Searching...</p>';

        const params = new URLSearchParams({ query });
        checkedGenres.forEach(genre => params.append('genres', genre));
        if (sortBy) params.append('sortBy', sortBy);

        try {
            const response = await fetch(`${API_BASE_URL}/api/books?${params.toString()}`);

            if (!response.ok) {
                throw new Error(`Server error: ${response.status}`);
            }

            const books = await response.json();
            const libraryIds = await fetchLibraryIds();
            renderBooks(books, libraryIds);
        } catch (err) {
            resultsDiv.innerHTML = '<p>An error occurred while searching for books. Please try again.</p>';
            console.error(err);
        }
    }

    
    async function fetchLibraryIds() {
        if (!window.currentUserId) {
            return new Set();
        }

        try {
            const response = await fetch('/Library/GetIds');

            if (!response.ok) {
                throw new Error(`Server error: ${response.status}`);
            }

            return new Set(await response.json());
        } catch (err) {
            console.error(err);
            return new Set();
        }
    }


    function renderBooks(books, libraryIds) {
        if (books.length === 0) {
            resultsDiv.innerHTML = '<p>No results found. Try a different search.</p>';
            return;
        }

        resultsDiv.innerHTML = books.map(book => `
            <div class="book-card">
                <div class="book-info">
                    <h3>${escapeHtml(book.title)}</h3>
                    <p>Author: ${escapeHtml(book.author)}</p>
                    <p>Year: ${book.firstPublishYear ?? '—'}</p>
                    <p>Genre: ${book.genre}</p>
                    <div class="book-actions">
                        ${libraryIds.has(book.id)
                            ? '<button class="add-to-library-btn" disabled>Added ✓</button>'
                            : `<label class="reading-status-label" for="status-${escapeHtml(book.id)}">Reading status</label>
                                <select id="status-${escapeHtml(book.id)}" class="reading-status-select">
                                    <option value="WantToRead">Want to read</option>
                                    <option value="CurrentlyReading">Currently reading</option>
                                    <option value="Read">Read</option>
                                </select>
                                <button class="add-to-library-btn">+ Add to library</button>`}
                        <a class="write-review-btn" href="${reviewUrl(book)}">Write a review</a>
                    </div>
                </div>
                <img src="${book.cover.url}" alt="${escapeHtml(book.title)} cover" class="book-cover" />
            </div>
        `).join('');

        document.querySelectorAll('.book-card').forEach((card, index) => {
            const button = card.querySelector('.add-to-library-btn:not([disabled])');
            if (!button) return;

            button.addEventListener('click', () => addToLibrary(books[index], card, button));
        });
    }

    async function addToLibrary(book, card, button) {
        if (!window.currentUserId) {
            window.location.href = '/Account/Login';
            return;
        }

        try {
            const token = document.querySelector(
                'input[name="__RequestVerificationToken"]'
            )?.value;

            if (!token) {
                throw new Error('Antiforgery token is missing.');
            }

            const response = await fetch('/Library/Add', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': token
                },
                body: JSON.stringify({
                    book: book,
                    status: card.querySelector('.reading-status-select').value
                })
            });

            if (!response.ok) {
                throw new Error(`Server error: ${response.status}`);
            }

            card.querySelector('.reading-status-select')?.remove();
            card.querySelector('.reading-status-label')?.remove();
            button.textContent = 'Added ✓';
            button.disabled = true;
        } catch (err) {
            console.error(err);
            alert('Failed to add book.');
        }
    }

    function escapeHtml(str) {
        const div = document.createElement('div');
        div.textContent = str ?? '';
        return div.innerHTML;
    }

    function reviewUrl(book) {
        const params = new URLSearchParams({
            bookId: book.id,
            title: book.title,
            author: book.author
        });
        if (book.cover && book.cover.coverId) params.append('coverId', book.cover.coverId);
            return `/Reviews/Write?${params.toString()}`;
    }
});