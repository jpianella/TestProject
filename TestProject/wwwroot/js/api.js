import { getPathFromUrl } from './router.js';

export async function browseFilesAndDirectories(path = '', page = 0, searchPattern = '*') {
    const response = await fetch(`${window.location.origin}/api/browse?path=${encodeURIComponent(path)}&page=${encodeURIComponent(page)}&searchPattern=${encodeURIComponent(searchPattern)}`);

    if (!response.ok)
    {
        const body = await response.json().catch(() => ({}));
        alert(`Browsing error: ${body.error ?? response.status}`);
        return null;
    }

    return await response.json();
}

export async function createDirectoryAsync(path, folderName) {
    if (!confirm(`Create '${folderName}' directory?`)) {
        return null;
    }

    const response = await fetch(`${window.location.origin}/api/create-directory?path=${encodeURIComponent(path)}&folderName=${encodeURIComponent(folderName)}`, {
        method: 'POST',
    });

    if (!response.ok) {
        const body = await response.json().catch(() => ({}));
        alert(`Create directory failed: ${body.error ?? response.status}`);
        return null;
    }

    return await response.json();
}

export async function deleteDirectoryAsync(path, folderName) {
    if (!confirm(`Delete '${folderName}' directory?`)) {
        return null;
    }

    const response = await fetch(`${window.location.origin}/api/delete-directory?path=${encodeURIComponent(path)}&folderName=${encodeURIComponent(folderName)}`, {
        method: 'DELETE',
    });

    if (!response.ok) {
        const body = await response.json().catch(() => ({}));
        alert(`Delete directory failed: ${body.error ?? response.status}`);
        return null;
    }

    return await response.json();
}

export async function deleteFileAsync(path, fileName) {
    if (!confirm(`Delete '${fileName}'?`)) {
        return null;
    }

    const response = await fetch(`${window.location.origin}/api/delete-file?path=${encodeURIComponent(path)}&fileName=${encodeURIComponent(fileName)}`, {
        method: 'DELETE',
    });

    if (!response.ok) {
        const body = await response.json().catch(() => ({}));
        alert(`Delete file failed: ${body.error ?? response.status}`);
        return null;
    }

    return await response.json();
}

export async function uploadFileAsync() {
    const fileInput = document.getElementById('file_input');

    const file = fileInput.files[0];
    if (!file) {
        alert('Choose a file first.');
        return null;
    }

    if (!confirm(`Upload '${file.name}'?`)) {
        return null;
    }

    const form = new FormData();
    form.append('file', file);

    const path = getPathFromUrl();
    const response = await fetch(`${window.location.origin}/api/upload?path=${encodeURIComponent(path)}`, {
        method: 'POST',
        body: form
    });

    if (!response.ok) {
        const body = await response.json().catch(() => ({}));
        console.log(body.errors);
        alert(`Upload failed: ${body.error ?? body.errors?.['']?.[0] ?? body.title ?? response.status}`);
        return null;
    }

    fileInput.value = '';
    return await response.json();
}
