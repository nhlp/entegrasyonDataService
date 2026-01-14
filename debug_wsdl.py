import xml.etree.ElementTree as ET

ns = {
    'wsdl': 'http://schemas.xmlsoap.org/wsdl/',
    'xs': 'http://www.w3.org/2001/XMLSchema',
    'tns': 'http://tempuri.org/'
}

try:
    tree = ET.parse('wsdl.xml')
    root = tree.getroot()

    # Find wsdl:types
    types = root.find('wsdl:types', ns)
    if types is None:
        print("No wsdl:types found")
        exit()

    # Find schema with targetNamespace="http://tempuri.org/"
    schema = None
    for child in types:
        if child.attrib.get('targetNamespace') == 'http://tempuri.org/':
            schema = child
            break
    
    if schema is None:
        print("No schema for http://tempuri.org/ found")
        exit()

    # Register xs namespace for find
    # ElementTree needs full tag with namespace
    element = schema.find(".//{http://www.w3.org/2001/XMLSchema}element[@name='getInboundDelivery']")
    
    if element is None:
        print("Element getInboundDelivery not found in schema")
        # List all elements to see what's there
        print("Available elements in tempuri schema:")
        for el in schema.findall(".//{http://www.w3.org/2001/XMLSchema}element"):
            print(el.attrib.get('name'))
    else:
        print("Found getInboundDelivery:")
        ET.dump(element)

except Exception as e:
    print(f"Error: {e}")
