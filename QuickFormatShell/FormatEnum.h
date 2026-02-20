#pragma once

#include <shobjidl_core.h>

class ConvertToCommand;

class FormatEnum : public IEnumExplorerCommand
{
public:
    FormatEnum(ConvertToCommand* parent);
    ~FormatEnum();

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;

    IFACEMETHODIMP Next(ULONG celt, IExplorerCommand** pCommands, ULONG* pceltFetched) override;
    IFACEMETHODIMP Skip(ULONG celt) override;
    IFACEMETHODIMP Reset() override;
    IFACEMETHODIMP Clone(IEnumExplorerCommand** ppEnum) override;

private:
    volatile LONG m_refCount = 1;
    ConvertToCommand* m_parent;
    ULONG m_index = 0;
    struct FormatInfo { const wchar_t* name; const wchar_t* arg; };
    static const FormatInfo s_formats[6];
};
