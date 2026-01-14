import xml.dom.minidom

def get_wsdl_info(filename):
    with open(filename, 'r', encoding='utf-8') as f:
        content = f.read()
    
    dom = xml.dom.minidom.parseString(content)
    
    # search for element name="addSKUBarcode"
    elements = dom.getElementsByTagName('xs:element')
    for el in elements:
        if el.getAttribute('name') == 'addSKUBarcode':
            print("Found addSKUBarcode element:")
            print(el.toxml())
            # Check complexType inside or type attribute
            
    # search for complexType name="ArrayOfENT003"
    ctypes = dom.getElementsByTagName('xs:complexType')
    for ct in ctypes:
        if ct.getAttribute('name') == 'ArrayOfENT003':
            print("\nFound ArrayOfENT003 complexType:")
            print(ct.toxml())

    # search for ProductBarcodeList
    for el in elements:
        if 'ProductBarcodeList' in el.getAttribute('name'):
            print(f"\nFound element with ProductBarcodeList: {el.getAttribute('name')}")
            print(el.toxml())
            
get_wsdl_info('wsdl.xml')
