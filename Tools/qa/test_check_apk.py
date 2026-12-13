import struct
import tempfile
import unittest
import zipfile
from pathlib import Path
from check_apk import manifest_info, elf_16k, verify

def xml_chunk(kind, header, body):
    return struct.pack("<HHI", kind, 8 + len(header), 8 + len(header) + len(body)) + header + body

def binary_manifest(target=36):
    strings = ["manifest", "package", "com.fermimirza.nusantaratd", "uses-sdk", "minSdkVersion", "targetSdkVersion"]
    data, offs = bytearray(), []
    for value in strings:
        raw = value.encode()
        offs.append(len(data))
        data += bytes([len(value), len(raw)]) + raw + b"\0"
    pool_header = struct.pack("<5I",len(strings),0,0x100,28+4*len(strings),0)
    pool = xml_chunk(1,pool_header,struct.pack("<"+"I"*len(offs),*offs)+data)
    def element(name,values):
        attrs = bytearray()
        for key,val,value_type in values:
            attrs += struct.pack("<IIIHBBI",0xffffffff,key,0xffffffff,8,0,value_type,val)
        ext = struct.pack("<II6H",0xffffffff,name,20,20,len(values),0,0,0)
        return xml_chunk(0x102,struct.pack("<II",1,0xffffffff),ext+attrs)
    elements = element(0,[(1,2,3)]) + element(3,[(4,26,0x10),(5,target,0x10)])
    return xml_chunk(3,b"",pool+elements)

def elf(page=16384):
    b=bytearray(120)
    b[:6]=b"\x7fELF\x02\x01"
    struct.pack_into("<Q",b,32,64)
    struct.pack_into("<HH",b,54,56,1)
    struct.pack_into("<II6Q",b,64,1,5,0,0,0,120,120,page)
    return bytes(b)

class ApkCheckTests(unittest.TestCase):
    def test_binary_manifest(self):
        self.assertEqual(manifest_info(binary_manifest()),{"package":"com.fermimirza.nusantaratd","min":26,"target":36})
    def test_elf_alignment(self):
        self.assertTrue(elf_16k(elf()))
        self.assertFalse(elf_16k(elf(4096)))
    def test_gate(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"test.apk"
            with zipfile.ZipFile(p,"w",zipfile.ZIP_DEFLATED) as z:
                z.writestr("AndroidManifest.xml",binary_manifest())
                z.writestr("lib/arm64-v8a/libunity.so",elf())
            self.assertEqual(verify(p,36,"com.fermimirza.nusantaratd",True)["errors"],[])
            self.assertTrue(verify(p,37,"com.fermimirza.nusantaratd",True)["errors"])
    def test_text_manifest(self):
        xml=b'<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="com.fermimirza.nusantaratd"><uses-sdk android:minSdkVersion="26" android:targetSdkVersion="36"/></manifest>'
        self.assertEqual(manifest_info(xml)["target"],36)

if __name__=="__main__": unittest.main()
