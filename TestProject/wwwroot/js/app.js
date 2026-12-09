import { browseFilesAndDirectories, createDirectoryAsync, deleteDirectoryAsync, deleteFileAsync, uploadFileAsync } from './api.js';
import { populateResults } from './components/results.js'
import { getPathFromUrl, goToRoot, onRouteChange } from './router.js';

let currentPage = 0;
let maxPage = 0;

async function changeDirectory() {
    const searchInput = document.getElementById('searchInput');
    searchInput.value = '';
    await loadAsync(0, '*');
}

async function clearSearchAsync() {
    const searchInput = document.getElementById('searchInput');
    let searchPattern = searchInput.value;
    if (searchPattern === '') {
        const currentSearchPattern = document.getElementById('current_search_pattern');
        if (currentSearchPattern.textContent === "'*'") {
            // do not clear a search if the current search already contains all to avoid resetting the page
            return;
        }
        searchPattern = '*';
        await loadAsync(0, searchPattern);
    }
}

function getSearchPattern() {
    const searchInput = document.getElementById('searchInput');
    let searchPattern = searchInput.value.trim();
    searchInput.value = searchPattern; // remove leading and trailing white space from input
    if (searchPattern === '') {
        searchPattern = '*';
    }
    return searchPattern;
}

async function loadAsync(page = 0, searchPattern = '*') {
    const path = getPathFromUrl();
    const result = await browseFilesAndDirectories(path, page, searchPattern);
    if (!result) {
        goToRoot();
    } else {
        maxPage = result.totalPages - 1;
        currentPage = result.page;
        populateResults(result, searchPattern);
    }
}

async function nextAsync() {
    if (currentPage < maxPage) {
        currentPage++;
        await loadAsync(currentPage, getSearchPattern());
    }
}

async function prevAsync() {
    if (currentPage > 0) {
        currentPage--;
        await loadAsync(currentPage, getSearchPattern());
    }
}

async function searchAsync() {
    await loadAsync(0, getSearchPattern());
}

async function submitCreateDirectoryAsync() {
    const path = getPathFromUrl();
    const folderNameInput = document.getElementById('directory_name');
    const folderName = folderNameInput.value.trim();
    if (folderName === '') {
        alert('Please enter a folder name.');
        return;
    }
    const result = await createDirectoryAsync(path, folderName);
    if (result?.success) {
        folderNameInput.value = '';        
        await loadAsync();
    }
}

async function submitDeleteDirectoryAsync(folderName) {
    const result = await deleteDirectoryAsync(getPathFromUrl(), folderName);
    if (result?.success) {
        await loadAsync();
    }
}

async function submitDeleteFileAsync(fileName) {
    const result = await deleteFileAsync(getPathFromUrl(), fileName);
    if (result?.success) {
        await loadAsync();
    }
}

async function submitUploadAsync() {
    const result = await uploadFileAsync();
    if (result?.success) {
        await loadAsync();
    }
}

// runs on every URL change
onRouteChange(changeDirectory)

// runs on first load
loadAsync();

// Event Listeners
const createDirectoryButton = document.getElementById('create_directory_button');
createDirectoryButton.addEventListener('click', submitCreateDirectoryAsync);

const prevButton = document.getElementById('prev_button');
prevButton.addEventListener('click', prevAsync);

const nextButton = document.getElementById('next_button');
nextButton.addEventListener('click', nextAsync);

const resultTbody = document.getElementById('resultTbody');
resultTbody.addEventListener('click', async (e) => {
    const button = e.target.closest('button[data-action="delete-directory"]');
    if (button) {
        await submitDeleteDirectoryAsync(button.dataset.name);
    }
});
resultTbody.addEventListener('click', async (e) => {
    const button = e.target.closest('button[data-action="delete-file"]');
    if (button) {
        await submitDeleteFileAsync(button.dataset.name);
    }
});

const searchButton = document.getElementById('searchButton');
searchButton.addEventListener('click', searchAsync);

const searchInput = document.getElementById('searchInput');
searchInput.addEventListener('input', clearSearchAsync);
searchInput.addEventListener('keydown', async (e) => {
    if (e.key === 'Enter') {
        await searchAsync();
    }
});

const uploadButton = document.getElementById('upload_button');
uploadButton.addEventListener('click', submitUploadAsync);