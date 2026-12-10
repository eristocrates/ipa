module Doxa.Aletheia.Extensions.Xml

open Doxa.Aletheia

open System
open System.Xml

open LitXml


module LitXml =

    let attrQName (prefix: string) (namespaceIri: string) (localName: string) (attributeValue: 'Value) : Attr =

        Ok((fun writer -> writer.WriteAttributeString(prefix, localName, namespaceIri, string attributeValue)), [])

    let attrNS (namespaceIri: string) (localName: string) (attributeValue: 'Value) : Attr =
        attrQName String.Empty namespaceIri localName attributeValue

    let ns (namespace_: 'Namespace) = attr "xmlns" namespace_

    let lang (language: 'Language) =
        attrQName "xml" "http://www.w3.org/XML/1998/namespace" "lang" language

    type NamespaceElementBuilder(prefix: string, namespaceIri: string, localName: string) =
        new(namespaceIri: string, localName: string) = NamespaceElementBuilder(String.Empty, namespaceIri, localName)

        member _.Yield(part: XmlPart) : XmlPart list = [ part ]

        member _.YieldFrom(parts: seq<XmlPart>) : XmlPart list = List.ofSeq parts

        member _.Zero() : XmlPart list = []

        member _.Combine(first: XmlPart list, second: XmlPart list) : XmlPart list = first @ second

        member _.Delay(computation: unit -> XmlPart list) = computation ()

        member _.For(source: seq<'T>, body: 'T -> XmlPart list) : XmlPart list =

            [ for item in source do
                  yield! body item ]

        member _.Run(parts: XmlPart list) : XmlPart =
            Ok(
                (fun writer ->
                    writer.WriteStartElement(prefix, localName, namespaceIri)

                    for part in parts do
                        part.Invoke writer

                    writer.WriteEndElement()),
                []
            )

    let elemQName (prefix: string) (namespaceIri: string) (localName: string) =

        NamespaceElementBuilder(prefix, namespaceIri, localName)

    let elemNS (namespaceIri: string) (localName: string) =

        NamespaceElementBuilder(namespaceIri, localName)

module owlxml =

    let owlElem (localName: string) =
        LitXml.elemNS "http://www.w3.org/2002/07/owl#" localName

    let Prefix = owlElem "Prefix"
    let Import = owlElem "Import"
    let Ontology = owlElem "Ontology"
    let Class = owlElem "Class"
    let Datatype = owlElem "Datatype"
    let ObjectProperty = owlElem "ObjectProperty"
    let DataProperty = owlElem "DataProperty"
    let AnnotationProperty = owlElem "AnnotationProperty"
    let NamedIndividual = owlElem "NamedIndividual"
    let AnonymousIndividual = owlElem "AnonymousIndividual"
    let Literal = owlElem "Literal"
    let Declaration = owlElem "Declaration"
    let ObjectInverseOf = owlElem "ObjectInverseOf"
    let DataIntersectionOf = owlElem "DataIntersectionOf"
    let DataUnionOf = owlElem "DataUnionOf"
    let DataComplementOf = owlElem "DataComplementOf"
    let DataOneOf = owlElem "DataOneOf"
    let FacetRestriction = owlElem "FacetRestriction"
    let DatatypeRestriction = owlElem "DatatypeRestriction"
    let ObjectIntersectionOf = owlElem "ObjectIntersectionOf"
    let ObjectUnionOf = owlElem "ObjectUnionOf"
    let ObjectComplementOf = owlElem "ObjectComplementOf"
    let ObjectOneOf = owlElem "ObjectOneOf"
    let ObjectSomeValuesFrom = owlElem "ObjectSomeValuesFrom"
    let ObjectAllValuesFrom = owlElem "ObjectAllValuesFrom"
    let ObjectHasValue = owlElem "ObjectHasValue"
    let ObjectHasSelf = owlElem "ObjectHasSelf"
    let ObjectMinCardinality = owlElem "ObjectMinCardinality"
    let ObjectMaxCardinality = owlElem "ObjectMaxCardinality"
    let ObjectExactCardinality = owlElem "ObjectExactCardinality"
    let DataSomeValuesFrom = owlElem "DataSomeValuesFrom"
    let DataAllValuesFrom = owlElem "DataAllValuesFrom"
    let DataHasValue = owlElem "DataHasValue"
    let DataMinCardinality = owlElem "DataMinCardinality"
    let DataMaxCardinality = owlElem "DataMaxCardinality"
    let DataExactCardinality = owlElem "DataExactCardinality"
    let SubClassOf = owlElem "SubClassOf"
    let EquivalentClasses = owlElem "EquivalentClasses"
    let DisjointClasses = owlElem "DisjointClasses"
    let DisjointUnion = owlElem "DisjointUnion"
    let ObjectPropertyChain = owlElem "ObjectPropertyChain"
    let SubObjectPropertyOf = owlElem "SubObjectPropertyOf"
    let EquivalentObjectProperties = owlElem "EquivalentObjectProperties"
    let DisjointObjectProperties = owlElem "DisjointObjectProperties"
    let ObjectPropertyDomain = owlElem "ObjectPropertyDomain"
    let ObjectPropertyRange = owlElem "ObjectPropertyRange"
    let InverseObjectProperties = owlElem "InverseObjectProperties"
    let FunctionalObjectProperty = owlElem "FunctionalObjectProperty"
    let InverseFunctionalObjectProperty = owlElem "InverseFunctionalObjectProperty"
    let ReflexiveObjectProperty = owlElem "ReflexiveObjectProperty"
    let IrreflexiveObjectProperty = owlElem "IrreflexiveObjectProperty"
    let SymmetricObjectProperty = owlElem "SymmetricObjectProperty"
    let AsymmetricObjectProperty = owlElem "AsymmetricObjectProperty"
    let TransitiveObjectProperty = owlElem "TransitiveObjectProperty"
    let SubDataPropertyOf = owlElem "SubDataPropertyOf"
    let EquivalentDataProperties = owlElem "EquivalentDataProperties"
    let DisjointDataProperties = owlElem "DisjointDataProperties"
    let DataPropertyDomain = owlElem "DataPropertyDomain"
    let DataPropertyRange = owlElem "DataPropertyRange"
    let FunctionalDataProperty = owlElem "FunctionalDataProperty"
    let DatatypeDefinition = owlElem "DatatypeDefinition"
    let HasKey = owlElem "HasKey"
    let SameIndividual = owlElem "SameIndividual"
    let DifferentIndividuals = owlElem "DifferentIndividuals"
    let ClassAssertion = owlElem "ClassAssertion"
    let ObjectPropertyAssertion = owlElem "ObjectPropertyAssertion"
    let NegativeObjectPropertyAssertion = owlElem "NegativeObjectPropertyAssertion"
    let DataPropertyAssertion = owlElem "DataPropertyAssertion"
    let NegativeDataPropertyAssertion = owlElem "NegativeDataPropertyAssertion"
    let IRI = owlElem "IRI"
    let AbbreviatedIRI = owlElem "AbbreviatedIRI"
    let Annotation = owlElem "Annotation"
    let AnnotationAssertion = owlElem "AnnotationAssertion"
    let SubAnnotationPropertyOf = owlElem "SubAnnotationPropertyOf"
    let AnnotationPropertyDomain = owlElem "AnnotationPropertyDomain"
    let AnnotationPropertyRange = owlElem "AnnotationPropertyRange"
    let _name (value: 'Value) = attr "name" value
    let _IRI (value: 'Value) = attr "IRI" value
    let _ontologyIRI (value: 'Value) = attr "ontologyIRI" value
    let _versionIRI (value: 'Value) = attr "versionIRI" value
    let _abbreviatedIRI (value: 'Value) = attr "abbreviatedIRI" value
    let _nodeID (value: 'Value) = attr "nodeID" value
    let _datatypeIRI (value: 'Value) = attr "datatypeIRI" value
    let _facet (value: 'Value) = attr "facet" value
    let _cardinality (value: 'Value) = attr "cardinality" value
