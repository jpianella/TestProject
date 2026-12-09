import { buildUrl } from '../router.js'

export function populateResults(result, searchPattern) {
    updateSummary(result, searchPattern);
    updateResultsTable(result);
    updatePageInfo(result);
}

function updateSummary(result, searchPattern) {
    const currentDirectory = document.getElementById('current_directory');
    currentDirectory.replaceChildren();
    if (result.path === '.') {
        currentDirectory.textContent = 'ROOT'
    } else {
        let currentLevelPath = '.';

        const rootLink = document.createElement('a');
        rootLink.textContent = "ROOT";
        rootLink.href = buildUrl(currentLevelPath);
        currentDirectory.append(rootLink);

        const levels = result.path.split("\\");
        for (let i = 0; i < levels.length; i++) {
            const level = levels[i];

            const label = document.createElement('label');
            label.textContent = "\\";
            currentDirectory.append(label);

            if (i < levels.length - 1) {
                currentLevelPath += `/${level}`;
                const levelLink = document.createElement('a');
                levelLink.textContent = level;
                levelLink.href = buildUrl(currentLevelPath);
                currentDirectory.append(levelLink);
            } else {
                const levelLabel = document.createElement('label');
                levelLabel.textContent = level;
                currentDirectory.append(levelLabel);
            }
        }
    }

    const currentSearchPattern = document.getElementById('current_search_pattern');
    currentSearchPattern.textContent = `'${searchPattern}'`;

    const directories = document.getElementById('directories');
    directories.textContent = result.folderCount;

    const files = document.getElementById('files');
    files.textContent = result.fileCount;

    const totalSize = document.getElementById('total_file_size');
    totalSize.textContent = formatSize(result.totalFileSize);
}

function updateResultsTable(result) {
    const tbody = document.getElementById('resultTbody');
    tbody.replaceChildren();

    for (const entry of result.entries) {
        const tr = document.createElement('tr');

        const name = document.createElement('td');
        if (entry.isDirectory) {
            const link = document.createElement('a');
            link.textContent = entry.name;
            link.href = buildUrl(entry.path);
            name.append(link);
        } else {
            name.textContent = entry.name;
        }

        const size = document.createElement('td');
        size.textContent = entry.isDirectory ? '' : formatSize(entry.size);
        size.style.textAlign = "center";

        const modified = document.createElement('td');
        modified.textContent = new Date(entry.modified).toLocaleDateString();
        modified.style.textAlign = "center";

        const actions = document.createElement('td');
        actions.style.textAlign = "center";
        if (entry.isDirectory) {
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = 'Delete';
            remove.dataset.action = 'delete-directory';
            remove.dataset.name = entry.name;
            actions.append(remove);
        } else {
            const download = document.createElement('a');
            download.textContent = 'Download';
            download.href = `/api/download?path=${encodeURIComponent(entry.path)}`;
            download.download = entry.name;   // hint to save instead of navigate            
            actions.append(download);
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = 'Delete';
            remove.dataset.action = 'delete-file';
            remove.dataset.name = entry.name;
            remove.style.marginLeft = '16px';
            actions.append(remove);
        }

        tr.append(name, size, modified, actions);
        tbody.append(tr);
    }    

    const resultTable = document.getElementById('resultTable');
    const noResults = document.getElementById('noResults');
    if (result.entries.length > 0) {
        resultTable.style.display = 'block';
        noResults.style.display = 'none'
    } else {
        resultTable.style.display = 'none';
        noResults.style.display = 'block'
    }
}

function updatePageInfo(result)
{
    const currentPageInfo = document.getElementById('current_page_info');
    currentPageInfo.textContent = `Page ${result.page + 1} of ${result.totalPages}`;

    const maxResults = document.getElementById('max_results');
    maxResults.textContent = `Maximum results per page: ${result.pageSize}`;
}

function formatSize(bytes) {
    if (bytes === 0) return '0 B';

    const units = ['B', 'KB', 'MB', 'GB'];
    const i = Math.min(Math.floor(Math.log(bytes) / Math.log(1024)), units.length - 1);
    const value = bytes / Math.pow(1024, i);

    return `${value.toFixed(i === 0 ? 0 : 1)} ${units[i]}`;
}