"""Preserve native declarations while selecting Windows bitness at runtime."""
import re

def split_arguments(parameters):
    parts=[];start=0;depth=0
    for index,char in enumerate(parameters):
        if char in '[(' :depth+=1
        elif char in '])':depth-=1
        elif char==',' and depth==0:parts.append(parameters[start:index]);start=index+1
    if parameters.strip():parts.append(parameters[start:])
    result=[]
    for part in parts:
        plain=re.sub(r'\[[^\]]+\]\s*','',part).strip()
        name=re.search(r'\b(\w+)\s*$',plain)
        if not name:raise ValueError('Unknown native parameter '+part)
        modifier=re.search(r'\b(ref|out|in)\b',plain)
        result.append((modifier[1]+' ' if modifier else '')+name[1])
    return ', '.join(result)

def bindings(source, expected_methods):
    sdk165_header = '#if UNITY_7000_0_OR_NEWER\n\t#if UNITY_EDITOR_64 || (UNITY_STANDALONE && !UNITY_EDITOR)\n\t\t#define STEAMWORKS_X64\n\t#elif UNITY_EDITOR_32 || (UNITY_STANDALONE && !UNITY_EDITOR)\n\t\t#define STEAMWORKS_X86\n\t#endif\n#else\n\t#if UNITY_EDITOR_64 || (UNITY_STANDALONE && !UNITY_EDITOR && UNITY_64)\n\t\t#define STEAMWORKS_X64\n\t#elif UNITY_EDITOR_32 || (UNITY_STANDALONE && !UNITY_EDITOR && !UNITY_64)\n\t\t#define STEAMWORKS_X86\n\t#endif\n#endif'
    if "#if UNITY_7000_0_OR_NEWER" in source:
        if source.count(sdk165_header)!=1:raise ValueError("Unexpected SDK 1.65 pointer header")
        source=source.replace(sdk165_header,'#if UNITY_EDITOR_64\n    #define STEAMWORKS_X64\n#endif',1)
    footer='\t}\n}\n\n#endif // !DISABLESTEAMWORKS\n'
    if not source.endswith(footer):raise ValueError('Unrecognized upstream binding footer')
    split=source.index('#region')
    return render_parts(source[:split],source[split:-len(footer)],expected_methods)

def render_parts(header,members,expected_methods):
    # Upstream header owns platform selection; pointer-size directives and DLL constants move to bindings.
    a=header.index('#if UNITY_EDITOR_64');b=header.index('\n#endif',a)+len('\n#endif')
    header=header[:a]+header[b:]
    a=header.index('#if STEAMWORKS_WIN && STEAMWORKS_X64');b=header.index('\n#endif',a)+len('\n#endif')
    header=header[:a]+header[b:]
    pattern=r'(?m)^[\t ]*\[DllImport\([^\n]+\)\]\n(?P<attributes>(?:[\t ]*\[[^\n]+\]\n)*)(?P<indent>[\t ]*)public static extern (?P<return>[\w.<>\[\]]+) (?P<name>\w+)\((?P<parameters>[^\n]*)\);'
    count=0
    def proxy(match):
        nonlocal count
        count+=1;indent=match['indent'];ret=match['return'];name=match['name'];args=split_arguments(match['parameters']);statement='return ' if ret!='void' else ''
        return match['attributes']+indent+'public static '+ret+' '+name+'('+match['parameters']+') {\n'+indent+'\tif (IntPtr.Size == 8) { '+statement+'Native64.'+name+'('+args+'); }\n'+indent+'\t'+('else ' if ret=='void' else '')+'{ '+statement+'Native32.'+name+'('+args+'); }\n'+indent+'}'
    proxies=re.sub(pattern,proxy,members)
    if count!=expected_methods or count!=len(re.findall(r'public static extern ',members)) or not count:raise ValueError('Native binding inventory mismatch')
    def bindings(name,library,ticket):
        return '\n\t\t[System.Security.SuppressUnmanagedCodeSecurity()]\n\t\tprivate static class '+name+' {\n'+library+'\n'+ticket+'\n'+members+'\n\t\t}\n'
    lib32='\t\t\tinternal const string NativeLibraryName = "steam_api";';ticket32='\t\t\tinternal const string NativeLibrary_SDKEncryptedAppTicket = "sdkencryptedappticket";'
    lib64='#if STEAMWORKS_WIN\n\t\t\tinternal const string NativeLibraryName = "steam_api64";\n#else\n'+lib32+'\n#endif'
    ticket64='#if STEAMWORKS_WIN\n\t\t\tinternal const string NativeLibrary_SDKEncryptedAppTicket = "sdkencryptedappticket64";\n#else\n'+ticket32+'\n#endif'
    return header+proxies+bindings('Native32',lib32,ticket32)+bindings('Native64',lib64,ticket64)+'\t}\n}\n\n#endif // !DISABLESTEAMWORKS\n'


def callbacks(s, expected_tables):
    old='#if (UNITY_EDITOR_WIN && !UNITY_EDITOR_64) || (!UNITY_EDITOR && UNITY_STANDALONE_WIN && !UNITY_64)\n\t#define NOTHISPTR\n#endif';
    if s.count(old)!=1:raise ValueError('Unexpected pointer directive count')
    s=s.replace(old,'')
    helper='\n\tinternal static class MatchmakingCallbackAbi {\n#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)\n\t\tinternal static bool NoThisPointer => IntPtr.Size == 4;\n#else\n\t\tinternal static bool NoThisPointer => false;\n#endif\n\t}\n'
    index=s.index('namespace Steamworks {',s.index('#endif',s.index('#if ENABLE_IL2CPP')))+len('namespace Steamworks {');s=s[:index]+helper+s[index:]
    blocks=list(re.finditer(r'#if NOTHISPTR\n(?P<no>.*?)#else\n(?P<this>.*?)#endif',s,re.S));
    if len(blocks)!=expected_tables:raise ValueError('Callback table count changed')
    mapping={}
    def block(match):
     no,yes=match['no'],match['this'];types=re.findall(r'(?:private|public) delegate \w+ (\w+)\(',no);methods=re.findall(r'private void (\w+)\(',no);
     if len(types)!=len(methods):raise ValueError('Callback declaration pairing changed')
     for t,m in zip(types,methods):mapping[m]=t
     for t in types+methods:
      no=re.sub(r'\b'+t+r'\b',t+'32',no)
     for m in methods:yes=re.sub(r'\b'+m+r'\b',m+'64',yes)
     return no+'\n'+yes
    s=re.sub(r'#if NOTHISPTR\n(?P<no>.*?)#else\n(?P<this>.*?)#endif',block,s,flags=re.S)
    s=s.replace('private VTable m_VTable;','private VTable m_VTable;\n\t\tprivate Delegate[] m_CallbackDelegates;')
    if s.count('private Delegate[] m_CallbackDelegates;')!=expected_tables:raise ValueError('Callback root count changed')
    counter=0
    def constructor(match):
     nonlocal counter
     entries=re.findall(r'(m_\w+)\s*=\s*(Internal\w+)',match['entries']);
     if not entries:raise ValueError('Callback entries missing')
     delegates=[];values=[]
     for i,(field,method) in enumerate(entries):
      t=mapping[method];delegates.append('\t\t\t\tMatchmakingCallbackAbi.NoThisPointer ? (Delegate)new '+t+'32('+method+'32) : new '+t+'('+method+'64)');values.append('\t\t\t\t'+field+' = Marshal.GetFunctionPointerForDelegate(m_CallbackDelegates['+str(i)+'])')
     counter+=1
     return 'm_CallbackDelegates = new Delegate[] {\n'+',\n'.join(delegates)+'\n\t\t\t};\n\t\t\tm_VTable = new VTable() {\n'+',\n'.join(values)+'\n\t\t\t};'
    s=re.sub(r'm_VTable = new VTable\(\) \{(?P<entries>.*?)\};',constructor,s,flags=re.S);
    if counter!=expected_tables:raise ValueError('Callback constructor count changed')
    for delegate_type in set(mapping.values()):
     expr=r'\[MarshalAs\(UnmanagedType.FunctionPtr\)\]\n(?P<indent>[\t ]*)public '+delegate_type+r' (?P<field>\w+);';s,n=re.subn(expr,lambda m:'public IntPtr '+m['field']+';',s);
     if n<1:raise ValueError('Callback field missing')
    if 'UNITY_64' in s or 'NOTHISPTR' in s:raise ValueError('Obsolete callback directive remains')
    return s
