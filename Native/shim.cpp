#include <Windows.h>
#include <string>
#include "twain.h"

typedef TW_UINT16 (TW_CALLINGSTYLE *DS_ENTRY)(
    pTW_IDENTITY pOrigin,
    TW_UINT32 DG,
    TW_UINT16 DAT,
    TW_UINT16 MSG,
    TW_MEMREF pData
);

extern "C" TW_UINT16 TW_CALLINGSTYLE DS_Entry(
    pTW_IDENTITY pOrigin,
    TW_UINT32 DG,
    TW_UINT16 DAT,
    TW_UINT16 MSG,
    TW_MEMREF pData
);

static INIT_ONCE g_initOnce = INIT_ONCE_STATIC_INIT;
static HMODULE g_managed = nullptr;
static DS_ENTRY g_entry = nullptr;

static std::wstring GetManagedPath() {
    HMODULE _self = nullptr;
    if(!GetModuleHandleExW(
        GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        reinterpret_cast<LPCWSTR>(&DS_Entry),
        &_self)) {
        return std::wstring();
    }

    wchar_t _path[MAX_PATH];
    const DWORD _length = GetModuleFileNameW(_self, _path, MAX_PATH);
    if(_length == 0 || _length >= MAX_PATH) {
        return std::wstring();
    }

    std::wstring _result(_path, _length);
    const auto _separator = _result.find_last_of(L"\\/");
    const auto _dot = _result.find_last_of(L'.');
    if(_dot != std::wstring::npos && (_separator == std::wstring::npos || _dot > _separator)) {
        _result.erase(_dot);
    }
    _result += L".Managed.dll";
    return _result;
}

static BOOL CALLBACK Initialize(PINIT_ONCE, PVOID, PVOID*) {
    const auto _path = GetManagedPath();
    if(_path.empty()) {
        OutputDebugStringW(L"Saraff.Twain.DSX: cannot resolve managed assembly path.\n");
        return TRUE;
    }

    g_managed = LoadLibraryExW(
        _path.c_str(),
        nullptr,
        LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_DEFAULT_DIRS);
    if(g_managed == nullptr) {
        g_managed = LoadLibraryW(_path.c_str());
    }
    if(g_managed == nullptr) {
        OutputDebugStringW(L"Saraff.Twain.DSX: cannot load managed assembly.\n");
        return TRUE;
    }

    g_entry = reinterpret_cast<DS_ENTRY>(GetProcAddress(g_managed, "DS_Entry"));
    if(g_entry == nullptr) {
        OutputDebugStringW(L"Saraff.Twain.DSX: DS_Entry export not found.\n");
    }
    return TRUE;
}

extern "C" TW_UINT16 TW_CALLINGSTYLE DS_Entry(
    pTW_IDENTITY pOrigin,
    TW_UINT32 DG,
    TW_UINT16 DAT,
    TW_UINT16 MSG,
    TW_MEMREF pData
) {
    InitOnceExecuteOnce(&g_initOnce, Initialize, nullptr, nullptr);
    if(g_entry == nullptr) {
        return TWRC_FAILURE;
    }
    return g_entry(pOrigin, DG, DAT, MSG, pData);
}
